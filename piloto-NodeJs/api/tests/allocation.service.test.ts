import { jest } from '@jest/globals';

type QR = {
  connect: any;
  startTransaction: any;
  commitTransaction: any;
  rollbackTransaction: any;
  release: any;
  query: any;
  manager: {
    getRepository: any;
    createQueryBuilder: any;
  };
};

function makeBuffers() {
  const b = (v: number) => Buffer.alloc(16, v);
  return { periodId: b(1), deptId: b(2), employeeId: b(3) };
}

async function importWithMocks({
  rows = [],
  updateAffected = 1,
  idemFind: idemFindValue = null,
  countResult = { allocated_count: 0, max_slots: 3 },
}: {
  rows?: Array<{ id: number }>;
  updateAffected?: number;
  idemFind?: any;
  countResult?: { allocated_count: number; max_slots: number };
}) {
  jest.resetModules();

  // Mock query to handle both SELECT for slot and COUNT for verification
  const queryMock = jest.fn() as any;
  queryMock
    .mockResolvedValueOnce(rows) // First call: SELECT slot
    .mockResolvedValueOnce([countResult]); // Second call: COUNT verification

  const qr: QR = {
    connect: jest.fn(),
    startTransaction: jest.fn(),
    commitTransaction: jest.fn(),
    rollbackTransaction: jest.fn(),
    release: jest.fn(),
    query: queryMock,
    manager: {
      getRepository: jest.fn(),
      createQueryBuilder: jest.fn(),
    },
  } as unknown as QR;

  // Repo stubs for IdempotencyKey
  const idemRepo = {
    findOne: (jest.fn() as any).mockResolvedValue(idemFindValue),
    insert: (jest.fn() as any).mockResolvedValue(undefined),
  };

  // Chainable update builder for DaySlot updates
  const updateBuilder = {
    update: (jest.fn() as any).mockReturnThis(),
    set: (jest.fn() as any).mockReturnThis(),
    where: (jest.fn() as any).mockReturnThis(),
    execute: (jest.fn() as any).mockResolvedValue({ affected: updateAffected }),
  };

  (qr.manager.getRepository as any).mockImplementation(() => idemRepo);
  (qr.manager.createQueryBuilder as any).mockReturnValue(updateBuilder);

  // Dynamically import modules and override their exports before importing the service
  const dsModule: any = await import('../src/data-source.js');
  dsModule.default.createQueryRunner = () => qr;

  const auditModule: any = await import('../src/services/audit.service.js');
  const auditSpy = (jest.fn() as any).mockResolvedValue(undefined);
  auditModule.AuditService.audit = auditSpy;

  const { AllocationService } = (await import('../src/services/allocation.service.js')) as any;

  return { AllocationService, qr, idemRepo, updateBuilder, auditSpy };
}

describe('AllocationService.allocateDay', () => {
  const day = '2025-12-25';
  const { periodId, deptId, employeeId } = makeBuffers();
  const baseReq = {
    periodId,
    deptId,
    day,
    employeeId,
    traceId: 'trace-1',
    requestId: 'req-1',
  } as const;

  test('returns FULL when no available slots and commits transaction; saves idempotency when key provided', async () => {
    const { AllocationService, qr, idemRepo, auditSpy } = await importWithMocks({ rows: [] });

    const res = await AllocationService.allocateDay({ ...baseReq, idemKey: 'k1' });

    expect(res).toEqual({ status: 'FULL', day });
    expect(qr.query).toHaveBeenCalled();
    expect(qr.commitTransaction).toHaveBeenCalled();
    expect(idemRepo.insert).toHaveBeenCalledWith(
      expect.objectContaining({ scope: 'alloc-day', key: 'k1' })
    );
    expect(auditSpy).toHaveBeenCalledWith(
      expect.any(Object),
      expect.objectContaining({ type: 'allocation.result', day, data: { status: 'FULL', day } })
    );
  });

  test('allocates successfully when slot available; updates row and stores idempotency; commits', async () => {
    const { AllocationService, qr, updateBuilder, idemRepo, auditSpy } = await importWithMocks({
      rows: [{ id: 123 }],
      updateAffected: 1,
      countResult: { allocated_count: 0, max_slots: 3 }, // Space available
    });

    const res = await AllocationService.allocateDay({ ...baseReq, idemKey: 'k2' });

    expect(qr.query).toHaveBeenCalled();
    expect(updateBuilder.execute).toHaveBeenCalled();
    expect(res).toEqual({ status: 'SUCCESS', day, slotId: 123 });
    expect(idemRepo.insert).toHaveBeenCalledWith(
      expect.objectContaining({ scope: 'alloc-day', key: 'k2', statusCode: 200 })
    );
    expect(auditSpy).toHaveBeenCalledWith(
      expect.any(Object),
      expect.objectContaining({ type: 'allocation.result', data: res })
    );
    expect(qr.commitTransaction).toHaveBeenCalled();
  });

  test('idempotency hit: returns cached response and rolls back without querying slots', async () => {
    const cached = { status: 'SUCCESS', day, slotId: 777 };
    const { AllocationService, qr, idemRepo } = await importWithMocks({
      idemFind: { responseJson: cached },
    });

    const res = await AllocationService.allocateDay({ ...baseReq, idemKey: 'k3' });

    expect(res).toEqual(cached);
    expect(idemRepo.findOne).toHaveBeenCalledWith({ where: { scope: 'alloc-day', key: 'k3' } });
    expect(qr.query).not.toHaveBeenCalled();
    expect(qr.rollbackTransaction).toHaveBeenCalled();
  });

  test('update lost race: returns FULL and rolls back when affected=0', async () => {
    const { AllocationService, qr, updateBuilder } = await importWithMocks({
      rows: [{ id: 55 }],
      updateAffected: 0,
      countResult: { allocated_count: 0, max_slots: 3 }, // Space was available but update failed
    });

    const res = await AllocationService.allocateDay({ ...baseReq });

    expect(qr.query).toHaveBeenCalled();
    expect(updateBuilder.execute).toHaveBeenCalled();
    expect(res).toEqual({ status: 'FULL', day });
    expect(qr.rollbackTransaction).toHaveBeenCalled();
  });
});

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
    return { periodId: b(4), deptId: b(5), employeeId: b(6) };
}

async function importWeekWithMocks(
    opts: {
        queries?: Array<Array<{ id: number }>> | 'all-available' | 'none-first';
        heldUpdatesOk?: boolean;
    } = {}
) {
    jest.resetModules();

    const qr: QR = {
        connect: jest.fn(),
        startTransaction: jest.fn(),
        commitTransaction: jest.fn(),
        rollbackTransaction: jest.fn(),
        release: jest.fn(),
        query: jest.fn(),
        manager: {
            getRepository: jest.fn(),
            createQueryBuilder: jest.fn(),
        },
    } as unknown as QR;

    // Configure query returns per day
    if (opts.queries === 'all-available' || !opts.queries) {
        let c = 0;
        qr.query.mockImplementation(() => Promise.resolve([{ id: ++c }]));
    } else if (opts.queries === 'none-first') {
        let called = false;
        qr.query.mockImplementation(() => {
            if (!called) {
                called = true;
                return Promise.resolve([]);
            }
            return Promise.resolve([{ id: 99 }]);
        });
    } else {
        let idx = 0;
        qr.query.mockImplementation(() => Promise.resolve(opts.queries![idx++] ?? []));
    }

    // IdempotencyKey repo (not used here but needed by audit or service)
    const idemRepo = { insert: jest.fn(), findOne: jest.fn() };

    // Update builder: first 7 executes for HELD (affected=1), last for ALLOCATED (affected=7)
    const exec = jest.fn() as any;
    for (let i = 0; i < 7; i++)
        exec.mockResolvedValueOnce({ affected: opts.heldUpdatesOk === false ? 0 : 1 } as any);
    exec.mockResolvedValueOnce({ affected: 7 } as any);
    const updateBuilder = {
        update: jest.fn().mockReturnThis(),
        set: jest.fn().mockReturnThis(),
        where: jest.fn().mockReturnThis(),
        execute: exec,
    };

    (qr.manager.getRepository as any).mockReturnValue(idemRepo);
    (qr.manager.createQueryBuilder as any).mockReturnValue(updateBuilder);

    // Wire AppDataSource and AuditService
    const dsModule: any = await import('../src/data-source.js');
    dsModule.default.createQueryRunner = () => qr;
    const auditModule: any = await import('../src/services/audit.service.js');
    auditModule.AuditService.audit = (jest.fn() as any).mockResolvedValue(undefined);

    const { AllocationService } = (await import('../src/services/allocation.service.js')) as any;
    return { AllocationService, qr };
}

describe('AllocationService.allocateWeek', () => {
    const startDay = '2025-06-02'; // Monday
    const { periodId, deptId, employeeId } = makeBuffers();
    const baseReq = {
        periodId,
        deptId,
        employeeId,
        startDay,
        traceId: 't-week',
        requestId: 'r-week',
    } as const;

    test('SUCCESS when all 7 days have available slots', async () => {
        const { AllocationService } = await importWeekWithMocks({ queries: 'all-available' });
        const res = await AllocationService.allocateWeek(baseReq);
        expect(res.status).toBe('SUCCESS');
        expect(res.startDay).toBe(startDay);
        expect(res.slots).toHaveLength(7);
    });

    test('FULL when first day has no slot', async () => {
        const { AllocationService } = await importWeekWithMocks({ queries: 'none-first' });
        const res = await AllocationService.allocateWeek(baseReq);
        expect(res.status).toBe('FULL');
        expect(res.startDay).toBe(startDay);
    });

    test('FULL when HELD update fails for a day (race)', async () => {
        const { AllocationService } = await importWeekWithMocks({ queries: 'all-available', heldUpdatesOk: false });
        const res = await AllocationService.allocateWeek(baseReq);
        expect(res.status).toBe('FULL');
    });
});

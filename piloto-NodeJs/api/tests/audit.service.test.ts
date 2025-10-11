import { jest } from '@jest/globals';

describe('AuditService.audit', () => {
    test('creates chain where entryHash depends on prevHash + payload', async () => {
        jest.resetModules();

        const insert = jest.fn() as any;
        const getOne = jest.fn() as any;
        const qb = {
            orderBy: jest.fn().mockReturnThis(),
            limit: jest.fn().mockReturnThis(),
            getOne,
        } as any;
        const repo = { createQueryBuilder: jest.fn().mockReturnValue(qb), insert } as any;
        const r = { manager: { getRepository: jest.fn().mockReturnValue(repo) } } as any;

        const mod = await import('../src/services/audit.service.js');
        const { AuditService } = mod as any;

        // First event: no last
        (getOne as any).mockResolvedValueOnce(null);
        await AuditService.audit(r, {
            traceId: 't1',
            requestId: 'r1',
            type: 'allocation.attempt',
            periodId: null,
            deptId: null,
            day: '2025-01-01',
            data: { a: 1 },
            confidential: false,
        });
        expect(insert).toHaveBeenCalledTimes(1);
        const firstInsertArg = insert.mock.calls[0][0] as any;
        expect(firstInsertArg.prevHash).toBeDefined();
        expect(firstInsertArg.entryHash).toBeDefined();

        // Second event: last exists, should use last.entryHash
        const last: any = { entryHash: firstInsertArg.entryHash };
        (getOne as any).mockResolvedValueOnce(last);
        await AuditService.audit(r, {
            traceId: 't2',
            requestId: 'r2',
            type: 'allocation.result',
            periodId: null,
            deptId: null,
            day: '2025-01-02',
            data: { b: 2 },
            confidential: false,
        });
        expect(insert).toHaveBeenCalledTimes(2);
        const secondInsertArg = insert.mock.calls[1][0] as any;
        expect(Buffer.compare(secondInsertArg.prevHash, last.entryHash)).toBe(0);
    });
});

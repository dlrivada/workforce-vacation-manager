import { z } from 'zod';

/**
 * Validates ISO date format (YYYY-MM-DD) with semantic correctness.
 * Using two-stage validation prevents RangeError on invalid dates
 * and rejects semantically invalid dates like "2023-02-30".
 */
const daySchema = z
  .string()
  .regex(/^\d{4}-\d{2}-\d{2}$/, 'Debe ser formato YYYY-MM-DD')
  .refine((dateString) => {
    const parsedDate = new Date(dateString);
    const isValidDate = !Number.isNaN(parsedDate.getTime());

    // Critical: Check validity before calling toISOString() to prevent RangeError
    if (!isValidDate) {
      return false;
    }

    // Ensure input matches canonical format (prevents auto-correction of invalid dates)
    const matchesOriginal = dateString === parsedDate.toISOString().slice(0, 10);
    return matchesOriginal;
  }, 'Fecha inválida (debe ser YYYY-MM-DD válida)');

/**
 * Schema for single day allocation requests.
 * IDs are 32-character hex strings (16 bytes) representing UUIDs without hyphens.
 */
export const dayRequestSchema = z.object({
  periodIdHex: z.string().length(32, 'Period ID debe tener 32 caracteres hex'),
  deptIdHex: z.string().length(32, 'Department ID debe tener 32 caracteres hex'),
  employeeIdHex: z.string().length(32, 'Employee ID debe tener 32 caracteres hex'),
  day: daySchema,
});

/**
 * Schema for week allocation requests.
 * Identical to dayRequestSchema but expects start day of week.
 */
export const weekRequestSchema = z.object({
  periodIdHex: z.string().length(32, 'Period ID debe tener 32 caracteres hex'),
  deptIdHex: z.string().length(32, 'Department ID debe tener 32 caracteres hex'),
  employeeIdHex: z.string().length(32, 'Employee ID debe tener 32 caracteres hex'),
  startDay: daySchema,
});

// Zod infers TypeScript types from schemas, keeping validation and types in sync
export type DayRequestBody = z.infer<typeof dayRequestSchema>;
export type WeekRequestBody = z.infer<typeof weekRequestSchema>;

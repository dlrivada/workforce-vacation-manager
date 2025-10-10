import { describe, it, expect } from '@jest/globals';

/**
 * Tests unitarios de utilidades y lógica pura
 */

// Función helper para generar días de una semana (extraída de allocation.service.ts)
function weekDays(start: string): string[] {
  const base = new Date(start + 'T00:00:00Z');
  const out: string[] = [];
  for (let i = 0; i < 7; i++) {
    const d = new Date(base);
    d.setUTCDate(base.getUTCDate() + i);
    out.push(d.toISOString().slice(0, 10));
  }
  return out.sort();
}

describe('weekDays utility function', () => {
  it('should generate 7 consecutive days', () => {
    const days = weekDays('2025-01-01');

    expect(days).toHaveLength(7);
    expect(days[0]).toBe('2025-01-01');
    expect(days[6]).toBe('2025-01-07');
  });

  it('should handle month boundaries correctly', () => {
    const days = weekDays('2025-01-29');

    expect(days).toHaveLength(7);
    expect(days[0]).toBe('2025-01-29');
    expect(days[1]).toBe('2025-01-30');
    expect(days[2]).toBe('2025-01-31');
    expect(days[3]).toBe('2025-02-01');
    expect(days[6]).toBe('2025-02-04');
  });

  it('should handle year boundaries correctly', () => {
    const days = weekDays('2024-12-30');

    expect(days).toHaveLength(7);
    expect(days[0]).toBe('2024-12-30');
    expect(days[1]).toBe('2024-12-31');
    expect(days[2]).toBe('2025-01-01');
    expect(days[6]).toBe('2025-01-05');
  });

  it('should handle leap year correctly', () => {
    const days = weekDays('2024-02-26');

    expect(days).toHaveLength(7);
    expect(days[0]).toBe('2024-02-26');
    expect(days[2]).toBe('2024-02-28');
    expect(days[3]).toBe('2024-02-29'); // Leap day
    expect(days[4]).toBe('2024-03-01');
    expect(days[6]).toBe('2024-03-03');
  });

  it('should return sorted days', () => {
    const days = weekDays('2025-03-10');

    for (let i = 1; i < days.length; i++) {
      expect(days[i] > days[i - 1]).toBe(true);
    }
  });

  it('should always return ISO format (YYYY-MM-DD)', () => {
    const days = weekDays('2025-05-15');

    const isoDateRegex = /^\d{4}-\d{2}-\d{2}$/;
    days.forEach((day) => {
      expect(day).toMatch(isoDateRegex);
    });
  });
});

describe('Date validation logic', () => {
  function isValidDate(dateString: string): boolean {
    // Verificar formato
    if (!dateString.match(/^\d{4}-\d{2}-\d{2}$/)) {
      return false;
    }

    // Parsear y validar que la fecha sea real
    const [year, month, day] = dateString.split('-').map(Number);
    const date = new Date(year, month - 1, day);

    // Verificar que la fecha parseada coincide con los valores dados
    return date.getFullYear() === year && date.getMonth() === month - 1 && date.getDate() === day;
  }

  it('should validate correct date format', () => {
    expect(isValidDate('2025-01-15')).toBe(true);
    expect(isValidDate('2024-12-31')).toBe(true);
    expect(isValidDate('2025-02-29')).toBe(false); // Not a leap year
    expect(isValidDate('2024-02-29')).toBe(true); // Leap year
  });

  it('should reject invalid date formats', () => {
    expect(isValidDate('15-01-2025')).toBe(false);
    expect(isValidDate('2025/01/15')).toBe(false);
    expect(isValidDate('01-15-2025')).toBe(false);
    expect(isValidDate('not-a-date')).toBe(false);
    expect(isValidDate('')).toBe(false);
  });

  it('should reject invalid dates', () => {
    expect(isValidDate('2025-13-01')).toBe(false); // Invalid month
    expect(isValidDate('2025-02-30')).toBe(false); // Invalid day
    expect(isValidDate('2025-04-31')).toBe(false); // April has 30 days
  });
});

describe('Hex ID validation logic', () => {
  function isValidHexId(hex: string): boolean {
    return hex.length === 32 && /^[0-9a-fA-F]{32}$/.test(hex);
  }

  it('should validate correct 32-char hex strings', () => {
    expect(isValidHexId('a'.repeat(32))).toBe(true);
    expect(isValidHexId('0123456789abcdef'.repeat(2))).toBe(true);
    expect(isValidHexId('AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA')).toBe(true);
  });

  it('should reject invalid hex strings', () => {
    expect(isValidHexId('a'.repeat(31))).toBe(false); // Too short
    expect(isValidHexId('a'.repeat(33))).toBe(false); // Too long
    expect(isValidHexId('x'.repeat(32))).toBe(false); // Invalid char
    expect(isValidHexId('123-456-789')).toBe(false); // Contains dashes
    expect(isValidHexId('')).toBe(false); // Empty
  });
});

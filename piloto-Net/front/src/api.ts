/**
 * API client with HATEOAS support
 *
 * PHILOSOPHY:
 * - Use these functions ONLY for entry points (initial requests)
 * - For subsequent actions, use followLink() from hateoas.ts
 * - This way we minimize hardcoded URLs and let the server drive navigation
 */

const API_BASE = 'https://localhost:5000';

/**
 * POST request with optional HATEOAS support
 * @param path - API path (only for entry points!)
 * @param body - Request body
 * @param options - Additional options (enableHateoas, headers)
 */
export async function post(
  path: string,
  body: any,
  options: { enableHateoas?: boolean; headers?: Record<string, string> } = {}
) {
  const headers: Record<string, string> = {
    'Content-Type': 'application/json',
    ...options.headers,
  };

  // Request HATEOAS links if enabled
  if (options.enableHateoas) {
    headers['Accept'] = 'application/hal+json';
  }

  const res = await fetch(`${API_BASE}${path}`, {
    method: 'POST',
    headers,
    body: JSON.stringify(body),
  });
  return res;
}

/**
 * GET request with optional HATEOAS support
 * @param path - API path (only for entry points!)
 * @param options - Additional options (enableHateoas, headers)
 */
export async function get(
  path: string,
  options: { enableHateoas?: boolean; headers?: Record<string, string> } = {}
) {
  const headers: Record<string, string> = {
    'Content-Type': 'application/json',
    ...options.headers,
  };

  // Request HATEOAS links if enabled
  if (options.enableHateoas) {
    headers['Accept'] = 'application/hal+json';
  }

  const res = await fetch(`${API_BASE}${path}`, {
    method: 'GET',
    headers,
  });
  return res;
}

/**
 * Entry point URLs - These are the ONLY hardcoded URLs in the app
 * Everything else should be discovered through HATEOAS links
 *
 * Philosophy: Think of these as "bookmarks" - the server will provide
 * all subsequent navigation through hypermedia links.
 */
export const API_ENTRY_POINTS = {
  // Worker endpoints
  allocateDay: '/requests/day',
  allocateWeek: '/requests/week',

  // Admin/HR endpoints
  dayAllocations: (day: string, deptId: string) =>
    `/admin/day-allocations?day=${day}&deptIdHex=${deptId}`,
  stats: '/admin/stats',
  checkDuplicates: '/admin/check-duplicates',
  checkConstraints: '/admin/check-constraints',
  auditTrail: '/admin/audit-trail',
  bootstrap: '/admin/bootstrap',

  // System
  health: '/health',
} as const;

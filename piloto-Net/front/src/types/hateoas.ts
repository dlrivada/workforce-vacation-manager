/**
 * HATEOAS Link representation
 * EN: Hypermedia link - server controls what actions are available
 * ES: Enlace hypermedia - el servidor controla qué acciones están disponibles
 *
 * Philosophy: The client NEVER hardcodes URLs or business logic.
 * The server provides links dynamically based on resource state.
 */
export interface Link {
  rel: string;
  href: string;
  method: string;
}

/**
 * Base interface for HATEOAS-enabled resources
 * EN: All hypermedia responses include a links array
 * ES: Todas las respuestas hypermedia incluyen un array de links
 */
export interface HypermediaResource {
  links?: Link[];
}

/**
 * Day allocation response with HATEOAS links
 */
export interface DayResponseWithLinks extends HypermediaResource {
  status: string;
  day: string;
  slotId?: number;
}

/**
 * Week allocation response with HATEOAS links
 */
export interface WeekResponseWithLinks extends HypermediaResource {
  status: string;
  startDay: string;
  slots?: Array<{ day: string; slotId: number }>;
}

/**
 * Day allocations query response with HATEOAS links
 */
export interface DayAllocationsResponseWithLinks extends HypermediaResource {
  day: string;
  deptIdHex: string;
  count: number;
  maxSlots: number;
  slots: Array<{
    slotId: number;
    slotNo: number;
    employeeIdHex: string;
    status: string;
  }>;
}

/**
 * System stats response with HATEOAS links
 */
export interface SystemStatsResponseWithLinks extends HypermediaResource {
  slots: {
    total: number;
    available: number;
    allocated: number;
    held: number;
  };
  audit: {
    totalEvents: number;
  };
}

/**
 * Link relationship constants matching backend
 * These are for TYPE CHECKING only - never use these to construct URLs!
 */
export const LinkRelationship = {
  Self: 'self',
  Cancel: 'cancel',
  CancelWeek: 'cancel-week',
  ViewAllocations: 'view-allocations',
  AllocateDay: 'allocate-day',
  AllocateWeek: 'allocate-week',
  CheckDuplicates: 'check-duplicates',
  CheckConstraints: 'check-constraints',
  Bootstrap: 'bootstrap',
  AuditTrail: 'audit-trail',
} as const;

/**
 * Helper function to find a link by relationship
 *
 * PHILOSOPHY: Instead of checking business rules (if status === 'HELD' && !isExpired...)
 * we simply check if the server provided the link. If the link exists, the action is allowed.
 */
export function findLink(resource: HypermediaResource, rel: string): Link | undefined {
  return resource.links?.find(link => link.rel === rel);
}

/**
 * Helper function to check if a resource has a specific link
 *
 * Usage in UI:
 * ```tsx
 * {hasLink(response, 'cancel') && (
 *   <button onClick={() => followLink(findLink(response, 'cancel')!)}>
 *     Cancel
 *   </button>
 * )}
 * ```
 *
 * This way the UI is driven by server state, not client-side business logic!
 */
export function hasLink(resource: HypermediaResource, rel: string): boolean {
  return !!findLink(resource, rel);
}

/**
 * Helper function to follow a link (execute the linked action)
 *
 * CRITICAL: This function uses the href from the link, NOT a hardcoded URL!
 * The server controls routing, the client just follows the provided links.
 */
export async function followLink(
  link: Link,
  body?: any
): Promise<Response> {
  const options: RequestInit = {
    method: link.method, // Server told us which HTTP method to use
    headers: {
      'Content-Type': 'application/json',
      'Accept': 'application/hal+json', // Request HATEOAS response
    },
  };

  if (body && (link.method === 'POST' || link.method === 'PUT' || link.method === 'PATCH')) {
    options.body = JSON.stringify(body);
  }

  // Use the href from the link - NEVER construct URLs manually!
  return fetch(link.href, options);
}

/**
 * Extract all links of a specific HTTP method
 * Useful for rendering action buttons
 */
export function getLinksByMethod(resource: HypermediaResource, method: string): Link[] {
  return resource.links?.filter(link => link.method === method) || [];
}

/**
 * Check if any action links are available (excludes 'self')
 * Useful to determine if a resource has any operations available
 */
export function hasActions(resource: HypermediaResource): boolean {
  return (resource.links?.some(link => link.rel !== 'self')) || false;
}

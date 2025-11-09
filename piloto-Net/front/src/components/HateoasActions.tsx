import { HypermediaResource, Link, findLink, hasLink, followLink, LinkRelationship } from '../types/hateoas';

interface HateoasActionsProps {
  resource: HypermediaResource;
  onActionComplete?: (result: any) => void;
}

/**
 * HateoasActions Component
 *
 * PHILOSOPHY: This component renders actions ONLY based on what links the server provides.
 * NO business logic like "if (status === 'HELD' && !isExpired(...))" is in the client!
 *
 * The server controls the UI by including/excluding links based on state.
 *
 * Example:
 * - If user can cancel, server includes { rel: "cancel", href: "...", method: "DELETE" }
 * - If user CANNOT cancel, server omits the cancel link
 * - Client just checks: hasLink(resource, 'cancel') ? show button : don't show button
 *
 * This is the core of HATEOAS: Hypermedia as the Engine of Application State.
 */
export function HateoasActions({ resource, onActionComplete }: HateoasActionsProps) {
  const handleAction = async (link: Link) => {
    try {
      const response = await followLink(link);
      const data = await response.json();

      if (response.ok) {
        console.log(`Action ${link.rel} succeeded:`, data);
        onActionComplete?.(data);
      } else {
        console.error(`Action ${link.rel} failed:`, data);
        alert(`Action failed: ${data.message || 'Unknown error'}`);
      }
    } catch (error) {
      console.error(`Error following link ${link.rel}:`, error);
      alert(`Network error: ${error}`);
    }
  };

  // Extract action links (exclude 'self' since it's not an action)
  const actionLinks = resource.links?.filter(link => link.rel !== LinkRelationship.Self) || [];

  if (actionLinks.length === 0) {
    return (
      <div className="hateoas-actions">
        <p className="text-gray-500 italic">No actions available</p>
      </div>
    );
  }

  return (
    <div className="hateoas-actions space-y-2">
      <h4 className="text-sm font-semibold text-gray-700">Available Actions:</h4>
      <div className="flex flex-wrap gap-2">
        {/* Cancel action - rendered ONLY if server provides the link */}
        {hasLink(resource, LinkRelationship.Cancel) && (
          <button
            onClick={() => handleAction(findLink(resource, LinkRelationship.Cancel)!)}
            className="px-4 py-2 bg-red-500 text-white rounded hover:bg-red-600 transition"
          >
            Cancel Day
          </button>
        )}

        {/* Cancel week action */}
        {hasLink(resource, LinkRelationship.CancelWeek) && (
          <button
            onClick={() => handleAction(findLink(resource, LinkRelationship.CancelWeek)!)}
            className="px-4 py-2 bg-red-600 text-white rounded hover:bg-red-700 transition"
          >
            Cancel Week
          </button>
        )}

        {/* View allocations */}
        {hasLink(resource, LinkRelationship.ViewAllocations) && (
          <button
            onClick={() => {
              const link = findLink(resource, LinkRelationship.ViewAllocations)!;
              // Navigate to the href (for GET requests, we can just open in new tab)
              window.open(link.href, '_blank');
            }}
            className="px-4 py-2 bg-blue-500 text-white rounded hover:bg-blue-600 transition"
          >
            View Allocations
          </button>
        )}

        {/* Allocate another day */}
        {hasLink(resource, LinkRelationship.AllocateDay) && (
          <button
            onClick={() => {
              const link = findLink(resource, LinkRelationship.AllocateDay)!;
              // Navigate back to the allocation form
              window.location.href = '/worker';
            }}
            className="px-4 py-2 bg-green-500 text-white rounded hover:bg-green-600 transition"
          >
            Allocate Another Day
          </button>
        )}

        {/* Allocate week */}
        {hasLink(resource, LinkRelationship.AllocateWeek) && (
          <button
            onClick={() => {
              const link = findLink(resource, LinkRelationship.AllocateWeek)!;
              window.location.href = '/worker#week';
            }}
            className="px-4 py-2 bg-green-600 text-white rounded hover:bg-green-700 transition"
          >
            Allocate Week
          </button>
        )}

        {/* Generic actions for any other links */}
        {actionLinks
          .filter(
            link =>
              ![
                LinkRelationship.Cancel,
                LinkRelationship.CancelWeek,
                LinkRelationship.ViewAllocations,
                LinkRelationship.AllocateDay,
                LinkRelationship.AllocateWeek,
              ].includes(link.rel as any)
          )
          .map(link => (
            <button
              key={link.rel}
              onClick={() => handleAction(link)}
              className="px-4 py-2 bg-gray-500 text-white rounded hover:bg-gray-600 transition"
            >
              {link.rel.split('-').map(word => word.charAt(0).toUpperCase() + word.slice(1)).join(' ')}
            </button>
          ))}
      </div>
    </div>
  );
}

/**
 * Example of what the OLD WAY looked like (DON'T DO THIS):
 *
 * ```tsx
 * function OldWayActions({ slot }) {
 *   // ❌ BAD: Client duplicates business logic
 *   const canCancel = slot.status === 'HELD' &&
 *                     new Date(slot.heldUntil) > new Date() &&
 *                     !slot.isExpired;
 *
 *   // ❌ BAD: Client hardcodes URLs
 *   const handleCancel = async () => {
 *     await fetch(`/requests/day/${slot.slotId}/cancel`, { method: 'DELETE' });
 *   };
 *
 *   return (
 *     <>
 *       {canCancel && <button onClick={handleCancel}>Cancel</button>}
 *     </>
 *   );
 * }
 * ```
 *
 * NEW WAY (HATEOAS):
 * - No business logic in client: ✅
 * - No hardcoded URLs: ✅
 * - Server controls UI through links: ✅
 * - API can evolve without breaking clients: ✅
 */

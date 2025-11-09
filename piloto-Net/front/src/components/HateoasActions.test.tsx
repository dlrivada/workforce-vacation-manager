import { describe, it, expect, vi } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { HateoasActions } from './HateoasActions';
import { LinkRelationship, type HypermediaResource } from '../types/hateoas';

describe('HateoasActions Component', () => {
  it('should render "No actions available" when resource has no links', () => {
    const resource: HypermediaResource = { links: [] };

    render(<HateoasActions resource={resource} />);

    expect(screen.getByText('No actions available')).toBeInTheDocument();
  });

  it('should render "No actions available" when resource only has self link', () => {
    const resource: HypermediaResource = {
      links: [{ rel: 'self', href: '/resource/123', method: 'GET' }],
    };

    render(<HateoasActions resource={resource} />);

    expect(screen.getByText('No actions available')).toBeInTheDocument();
  });

  it('should render Cancel Day button when cancel link is provided', () => {
    const resource: HypermediaResource = {
      links: [
        { rel: 'self', href: '/day/123', method: 'GET' },
        { rel: LinkRelationship.Cancel, href: '/day/123/cancel', method: 'DELETE' },
      ],
    };

    render(<HateoasActions resource={resource} />);

    expect(screen.getByText('Cancel Day')).toBeInTheDocument();
  });

  it('should NOT render Cancel Day button when cancel link is NOT provided', () => {
    const resource: HypermediaResource = {
      links: [{ rel: 'self', href: '/day/123', method: 'GET' }],
    };

    render(<HateoasActions resource={resource} />);

    expect(screen.queryByText('Cancel Day')).not.toBeInTheDocument();
  });

  it('should render Cancel Week button when cancel-week link is provided', () => {
    const resource: HypermediaResource = {
      links: [
        { rel: 'self', href: '/week/123', method: 'GET' },
        { rel: LinkRelationship.CancelWeek, href: '/week/123/cancel', method: 'DELETE' },
      ],
    };

    render(<HateoasActions resource={resource} />);

    expect(screen.getByText('Cancel Week')).toBeInTheDocument();
  });

  it('should render View Allocations button when view-allocations link is provided', () => {
    const resource: HypermediaResource = {
      links: [
        { rel: 'self', href: '/day/123', method: 'GET' },
        {
          rel: LinkRelationship.ViewAllocations,
          href: '/admin/day-allocations?day=2026-12-25',
          method: 'GET',
        },
      ],
    };

    render(<HateoasActions resource={resource} />);

    expect(screen.getByText('View Allocations')).toBeInTheDocument();
  });

  it('should render Allocate Another Day button when allocate-day link is provided', () => {
    const resource: HypermediaResource = {
      links: [
        { rel: 'self', href: '/day/123', method: 'GET' },
        { rel: LinkRelationship.AllocateDay, href: '/requests/day', method: 'POST' },
      ],
    };

    render(<HateoasActions resource={resource} />);

    expect(screen.getByText('Allocate Another Day')).toBeInTheDocument();
  });

  it('should render Allocate Week button when allocate-week link is provided', () => {
    const resource: HypermediaResource = {
      links: [
        { rel: 'self', href: '/day/123', method: 'GET' },
        { rel: LinkRelationship.AllocateWeek, href: '/requests/week', method: 'POST' },
      ],
    };

    render(<HateoasActions resource={resource} />);

    expect(screen.getByText('Allocate Week')).toBeInTheDocument();
  });

  it('should render multiple action buttons when multiple links are provided', () => {
    const resource: HypermediaResource = {
      links: [
        { rel: 'self', href: '/day/123', method: 'GET' },
        { rel: LinkRelationship.Cancel, href: '/day/123/cancel', method: 'DELETE' },
        {
          rel: LinkRelationship.ViewAllocations,
          href: '/admin/day-allocations?day=2026-12-25',
          method: 'GET',
        },
        { rel: LinkRelationship.AllocateDay, href: '/requests/day', method: 'POST' },
      ],
    };

    render(<HateoasActions resource={resource} />);

    expect(screen.getByText('Cancel Day')).toBeInTheDocument();
    expect(screen.getByText('View Allocations')).toBeInTheDocument();
    expect(screen.getByText('Allocate Another Day')).toBeInTheDocument();
  });

  it('should call followLink when action button is clicked', async () => {
    const resource: HypermediaResource = {
      links: [
        { rel: 'self', href: '/day/123', method: 'GET' },
        { rel: LinkRelationship.Cancel, href: '/day/123/cancel', method: 'DELETE' },
      ],
    };

    global.fetch = vi.fn().mockResolvedValue({
      ok: true,
      json: async () => ({ status: 'CANCELLED' }),
    });

    const onActionComplete = vi.fn();

    render(<HateoasActions resource={resource} onActionComplete={onActionComplete} />);

    const cancelButton = screen.getByText('Cancel Day');
    fireEvent.click(cancelButton);

    await waitFor(() => {
      expect(global.fetch).toHaveBeenCalledWith(
        '/day/123/cancel',
        expect.objectContaining({
          method: 'DELETE',
        })
      );
    });

    await waitFor(() => {
      expect(onActionComplete).toHaveBeenCalledWith({ status: 'CANCELLED' });
    });
  });

  it('should render generic action buttons for unknown link relations', () => {
    const resource: HypermediaResource = {
      links: [
        { rel: 'self', href: '/resource/123', method: 'GET' },
        { rel: 'custom-action', href: '/resource/123/custom', method: 'POST' },
      ],
    };

    render(<HateoasActions resource={resource} />);

    // Generic action should format the rel: "custom-action" -> "Custom Action"
    expect(screen.getByText('Custom Action')).toBeInTheDocument();
  });

  it('should demonstrate HATEOAS philosophy: UI driven by server state', () => {
    // Scenario: User allocated a day successfully
    const successResponse: HypermediaResource = {
      links: [
        { rel: 'self', href: '/day/123', method: 'GET' },
        { rel: LinkRelationship.Cancel, href: '/day/123/cancel', method: 'DELETE' }, // Server allows cancellation
        { rel: LinkRelationship.AllocateDay, href: '/requests/day', method: 'POST' },
      ],
    };

    const { rerender } = render(<HateoasActions resource={successResponse} />);

    // Client shows Cancel button because server provided the link
    expect(screen.getByText('Cancel Day')).toBeInTheDocument();

    // Scenario: Day is now FULL, server stops providing cancel link
    const fullDayResponse: HypermediaResource = {
      links: [
        { rel: 'self', href: '/day/123', method: 'GET' },
        // NO cancel link - server controls this based on state
        { rel: LinkRelationship.AllocateDay, href: '/requests/day', method: 'POST' },
      ],
    };

    rerender(<HateoasActions resource={fullDayResponse} />);

    // Cancel button disappears - UI adapts to server state without client-side business logic
    expect(screen.queryByText('Cancel Day')).not.toBeInTheDocument();
  });
});

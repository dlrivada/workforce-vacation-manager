import { describe, it, expect, vi, beforeEach } from 'vitest';
import {
  findLink,
  hasLink,
  followLink,
  getLinksByMethod,
  hasActions,
  LinkRelationship,
  type HypermediaResource,
  type Link,
} from './hateoas';

describe('HATEOAS Utilities', () => {
  describe('findLink', () => {
    it('should find a link by rel', () => {
      const resource: HypermediaResource = {
        links: [
          { rel: 'self', href: '/resource/123', method: 'GET' },
          { rel: 'cancel', href: '/resource/123/cancel', method: 'DELETE' },
        ],
      };

      const link = findLink(resource, 'cancel');
      expect(link).toBeDefined();
      expect(link?.rel).toBe('cancel');
      expect(link?.href).toBe('/resource/123/cancel');
      expect(link?.method).toBe('DELETE');
    });

    it('should return undefined if link not found', () => {
      const resource: HypermediaResource = {
        links: [{ rel: 'self', href: '/resource/123', method: 'GET' }],
      };

      const link = findLink(resource, 'nonexistent');
      expect(link).toBeUndefined();
    });

    it('should handle resource without links', () => {
      const resource: HypermediaResource = {};
      const link = findLink(resource, 'cancel');
      expect(link).toBeUndefined();
    });
  });

  describe('hasLink', () => {
    it('should return true if link exists', () => {
      const resource: HypermediaResource = {
        links: [
          { rel: 'self', href: '/resource/123', method: 'GET' },
          { rel: 'cancel', href: '/resource/123/cancel', method: 'DELETE' },
        ],
      };

      expect(hasLink(resource, 'cancel')).toBe(true);
    });

    it('should return false if link does not exist', () => {
      const resource: HypermediaResource = {
        links: [{ rel: 'self', href: '/resource/123', method: 'GET' }],
      };

      expect(hasLink(resource, 'cancel')).toBe(false);
    });

    it('should return false if resource has no links', () => {
      const resource: HypermediaResource = {};
      expect(hasLink(resource, 'cancel')).toBe(false);
    });
  });

  describe('followLink', () => {
    beforeEach(() => {
      global.fetch = vi.fn();
    });

    it('should make a request with the correct method and URL', async () => {
      const link: Link = {
        rel: 'cancel',
        href: 'https://api.example.com/resource/123/cancel',
        method: 'DELETE',
      };

      (global.fetch as any).mockResolvedValue({
        ok: true,
        json: async () => ({ success: true }),
      });

      await followLink(link);

      expect(global.fetch).toHaveBeenCalledWith(
        'https://api.example.com/resource/123/cancel',
        expect.objectContaining({
          method: 'DELETE',
          headers: expect.objectContaining({
            'Content-Type': 'application/json',
            Accept: 'application/hal+json',
          }),
        })
      );
    });

    it('should include body for POST requests', async () => {
      const link: Link = {
        rel: 'create',
        href: 'https://api.example.com/resource',
        method: 'POST',
      };

      const body = { name: 'Test' };

      (global.fetch as any).mockResolvedValue({
        ok: true,
        json: async () => ({ id: 123 }),
      });

      await followLink(link, body);

      expect(global.fetch).toHaveBeenCalledWith(
        'https://api.example.com/resource',
        expect.objectContaining({
          method: 'POST',
          body: JSON.stringify(body),
        })
      );
    });

    it('should not include body for GET requests', async () => {
      const link: Link = {
        rel: 'self',
        href: 'https://api.example.com/resource/123',
        method: 'GET',
      };

      (global.fetch as any).mockResolvedValue({
        ok: true,
        json: async () => ({ id: 123 }),
      });

      await followLink(link);

      const callArgs = (global.fetch as any).mock.calls[0][1];
      expect(callArgs.body).toBeUndefined();
    });
  });

  describe('getLinksByMethod', () => {
    it('should return links matching the method', () => {
      const resource: HypermediaResource = {
        links: [
          { rel: 'self', href: '/resource/123', method: 'GET' },
          { rel: 'view', href: '/resource/123/view', method: 'GET' },
          { rel: 'cancel', href: '/resource/123/cancel', method: 'DELETE' },
          { rel: 'update', href: '/resource/123', method: 'PUT' },
        ],
      };

      const getLinks = getLinksByMethod(resource, 'GET');
      expect(getLinks).toHaveLength(2);
      expect(getLinks.every((link) => link.method === 'GET')).toBe(true);
    });

    it('should return empty array if no links match', () => {
      const resource: HypermediaResource = {
        links: [{ rel: 'self', href: '/resource/123', method: 'GET' }],
      };

      const deleteLinks = getLinksByMethod(resource, 'DELETE');
      expect(deleteLinks).toHaveLength(0);
    });

    it('should return empty array if resource has no links', () => {
      const resource: HypermediaResource = {};
      const links = getLinksByMethod(resource, 'GET');
      expect(links).toHaveLength(0);
    });
  });

  describe('hasActions', () => {
    it('should return true if resource has action links (excluding self)', () => {
      const resource: HypermediaResource = {
        links: [
          { rel: 'self', href: '/resource/123', method: 'GET' },
          { rel: 'cancel', href: '/resource/123/cancel', method: 'DELETE' },
        ],
      };

      expect(hasActions(resource)).toBe(true);
    });

    it('should return false if resource only has self link', () => {
      const resource: HypermediaResource = {
        links: [{ rel: 'self', href: '/resource/123', method: 'GET' }],
      };

      expect(hasActions(resource)).toBe(false);
    });

    it('should return false if resource has no links', () => {
      const resource: HypermediaResource = {};
      expect(hasActions(resource)).toBe(false);
    });
  });

  describe('LinkRelationship constants', () => {
    it('should have all expected link relationships defined', () => {
      expect(LinkRelationship.Self).toBe('self');
      expect(LinkRelationship.Cancel).toBe('cancel');
      expect(LinkRelationship.CancelWeek).toBe('cancel-week');
      expect(LinkRelationship.ViewAllocations).toBe('view-allocations');
      expect(LinkRelationship.AllocateDay).toBe('allocate-day');
      expect(LinkRelationship.AllocateWeek).toBe('allocate-week');
      expect(LinkRelationship.CheckDuplicates).toBe('check-duplicates');
      expect(LinkRelationship.CheckConstraints).toBe('check-constraints');
      expect(LinkRelationship.Bootstrap).toBe('bootstrap');
      expect(LinkRelationship.AuditTrail).toBe('audit-trail');
    });
  });

  describe('HATEOAS Philosophy Tests', () => {
    it('should enable client to render UI based on server-provided links', () => {
      // This test demonstrates the HATEOAS philosophy:
      // Client renders actions ONLY if server provides the link

      const resourceWithCancelAction: HypermediaResource = {
        links: [
          { rel: 'self', href: '/slot/123', method: 'GET' },
          { rel: 'cancel', href: '/slot/123/cancel', method: 'DELETE' },
        ],
      };

      const resourceWithoutCancelAction: HypermediaResource = {
        links: [{ rel: 'self', href: '/slot/456', method: 'GET' }],
      };

      // Client should show cancel button ONLY if link exists
      expect(hasLink(resourceWithCancelAction, 'cancel')).toBe(true);
      expect(hasLink(resourceWithoutCancelAction, 'cancel')).toBe(false);
    });

    it('should prevent client from hardcoding business logic', () => {
      // BAD (old way): Client checks business rules
      // if (slot.status === 'HELD' && !isExpired(slot.heldUntil)) { showCancel(); }

      // GOOD (HATEOAS way): Client checks if server provided the link
      const resource: HypermediaResource = {
        links: [
          { rel: 'self', href: '/slot/123', method: 'GET' },
          { rel: 'cancel', href: '/slot/123/cancel', method: 'DELETE' },
        ],
      };

      // Server controls what actions are available via links
      const canCancel = hasLink(resource, 'cancel'); // ✅ Correct
      expect(canCancel).toBe(true);
    });
  });
});

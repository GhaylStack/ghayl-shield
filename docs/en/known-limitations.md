# Known limitations

Evidence stays in its approved repository. A review can include up to 500 events per control. Approval neither closes the risk nor certifies compliance.

## Access boundary

The workspace is shared across the tenant. Grant these permissions only to people who may see all its records. Use a non-root tenant without impersonation. Use two separate managers for submission and review.

A normalized record code is unique inside one tenant. The API returns paged lists. Inspect all pages before concluding a code is missing.

## Deployment decision

The browser tests use simulated HTTP responses. Verify real persistence, access denial, backups and recovery in your environment before handling operational records.

[Testing](testing.md) · [Roadmap](roadmap.md)

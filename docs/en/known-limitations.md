# Known limitations

Evidence stays in its approved repository. Activity loads 20 events at a time. Narrow CSV exports to 2,000 controls or fewer. Each control supports one current corrective action. Approval neither closes the risk nor certifies compliance.

## Access boundary

Use a non-root tenant. Grant View and Manage to the owner and the independent reviewer, then grant both permissions for their active organization unit. AccessAll covers every active unit in that tenant. Impersonation blocks changes and downloads.

A normalized record code is unique inside one tenant and unit. The API returns paged lists. Inspect all pages before concluding a code is missing.

## Deployment decision

The layout tests simulate HTTP. A separate local two-session check uses real HTTP. Verify real persistence, access denial, backups and recovery in your environment before handling operational records.

[Testing](testing.md) · [Roadmap](roadmap.md)

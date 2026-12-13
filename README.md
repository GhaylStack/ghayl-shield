# Ghayl Shield

[العربية](README.ar.md) · [GitHub](https://github.com/GhaylStack/ghayl-shield) · [Actions](https://github.com/GhaylStack/ghayl-shield/actions)

A control owner can submit an evidence reference for independent review and follow the reasons for a return.

**Private development build** · Governance, risks and controls · `/shield`

## Run locally

Use the prepared checkout with the generated solution and migration. Install .NET SDK 11.0.101, Node.js 26.14.0 and Docker with Linux containers.

- Windows · `.\run-local.cmd`
- Bash · `bash run-local.sh`
- Dashboard default · `http://localhost:5174/shield` · Check the assigned port in Aspire.

The workspace is shared across the tenant. Grant these permissions only to people who may see all its records. Use a non-root tenant without impersonation. Use two separate managers for submission and review.

`Permissions.Shield.Records.View` · `Permissions.Shield.Records.Manage`

## First check

Submit EV-007 as the owner of AC-1. Deny self-review and have a second manager return the evidence with a reason.

Evidence stays in its approved repository. A review can include up to 500 events per control. Approval neither closes the risk nor certifies compliance.

## Handbook

[Introduction](docs/en/introduction.md) · [Quick start](docs/en/quickstart.md) · [User guide](docs/en/product.md) · [Architecture](docs/en/architecture.md) · [Development](docs/en/development.md) · [Testing](docs/en/testing.md) · [Deployment](docs/en/deployment.md) · [Known limitations](docs/en/known-limitations.md) · [Roadmap](docs/en/roadmap.md)

Build the local handbook with `npm install --ignore-scripts` then `npm run docs:build`. Open `site/index.html`.

[Competitor research](docs/research/competitors.md) · [Verification status](docs/TEST-EVIDENCE.md) · [GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b)

Keep the original LICENSE, NOTICE, third-party notices and font licenses with redistributed source.

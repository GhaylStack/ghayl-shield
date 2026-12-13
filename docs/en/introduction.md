# Introduction

A control owner can submit an evidence reference for independent review and follow the reasons for a return.

## A first decision

Submit EV-007 as the owner of AC-1. Deny self-review and have the assigned reviewer return the evidence with a reason.

Follow the [user guide](product.md) with synthetic data. Read the [current limits](known-limitations.md) before entering sensitive records.

## Who can use it

Use a non-root tenant. Grant View and Manage to the owner and the independent reviewer, then grant both permissions for their active organization unit. AccessAll covers every active unit in that tenant. Impersonation blocks changes and downloads.

`Permissions.Shield.Records.View` · `Permissions.Shield.Records.Manage`

This private development repository owns its application source. Its pinned foundation is [GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b). [GitHub](https://github.com/GhaylStack/ghayl-shield) · [Quick start](quickstart.md)

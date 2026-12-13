# Ghayl Shield · Windows verification

2026-12-13 · Windows, .NET SDK 11.0.101, Python 3.13.16, Docker Engine 29.10.1. Independent checkouts from the private implementation branch. Each result below applies only to its linked revision.

تخص النتائج الالتزام المحدد في كل قسم. لا تثبت هذه الفحوص نجاح GitHub Actions أو اكتمال متطلبات الإصدار.

## Commands

Run from a clean repository root with Python UTF-8 mode enabled. The HTTP step requires the source gate and a successful unit suite.

```powershell
$env:PYTHONUTF8=1
$env:DOTNET_PROCESSOR_COUNT=4
python scripts/validate-repository.py
python .github/scripts/check-product.py
dotnet test src/Tests/Shield.Tests/Shield.Tests.csproj -c Release --logger 'trx;LogFileName=unit.trx'
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --filter 'FullyQualifiedName~ProductBoundaryTests' --blame-hang-timeout 8min --blame-hang-dump-type none --logger 'trx;LogFileName=http.trx'
```

## [f92365462806](https://github.com/GhaylStack/ghayl-shield/commit/f92365462806c57b05b84a2a6333cb77b5ba0634)

Bilingual documentation, product metadata, XML and source provenance validated.
Verified GhaylShield source, migration and test selection.

**unit** · 9/9 passed. Exit code 0.

- Passed · `Shield.Tests.RulesTests.TreatmentAndAcceptanceHaveSeparateOwnersAndDeadlines`
- Passed · `Shield.Tests.RulesTests.ReassignmentCannotPromoteSubmitterToReviewer`
- Passed · `Shield.Tests.RulesTests.ScopeAndDate`
- Passed · `Shield.Tests.RulesTests.RenewalPreservesEvidenceAndRejectsReplayedDecisions`
- Passed · `Shield.Tests.RulesTests.RevisionContinuesBeyondFiveHundredWithBoundedLatestPage`
- Passed · `Shield.Tests.RulesTests.ExportEscapesText(input: "=1+1", expected: "\"'=1+1\"")`
- Passed · `Shield.Tests.RulesTests.ReviewerMustBeIndependentAndReturnRequiresReason`
- Passed · `Shield.Tests.RulesTests.ExportEscapesText(input: "  @x", expected: "\"'  @x\"")`
- Passed · `Shield.Tests.RulesTests.ExportEscapesText(input: "غيل,\"أ\"", expected: "\"غيل,\"\"أ\"\"\"")`

http · no completed run recorded.

## [8ef5291c3514](https://github.com/GhaylStack/ghayl-shield/commit/8ef5291c3514fe4e8041c70789791c60de92c65a)

Bilingual documentation, product metadata, XML and source provenance validated.
Missing InitialShield.

**unit** · 9/9 passed. Exit code 0.

- Passed · `Shield.Tests.RulesTests.RevisionContinuesBeyondFiveHundredWithBoundedLatestPage`
- Passed · `Shield.Tests.RulesTests.ExportEscapesText(input: "=1+1", expected: "\"'=1+1\"")`
- Passed · `Shield.Tests.RulesTests.TreatmentAndAcceptanceHaveSeparateOwnersAndDeadlines`
- Passed · `Shield.Tests.RulesTests.RenewalPreservesEvidenceAndRejectsReplayedDecisions`
- Passed · `Shield.Tests.RulesTests.ScopeAndDate`
- Passed · `Shield.Tests.RulesTests.ReassignmentCannotPromoteSubmitterToReviewer`
- Passed · `Shield.Tests.RulesTests.ReviewerMustBeIndependentAndReturnRequiresReason`
- Passed · `Shield.Tests.RulesTests.ExportEscapesText(input: "  @x", expected: "\"'  @x\"")`
- Passed · `Shield.Tests.RulesTests.ExportEscapesText(input: "غيل,\"أ\"", expected: "\"غيل,\"\"أ\"\"\"")`

http · no completed run recorded.

## [47605c6357df](https://github.com/GhaylStack/ghayl-shield/commit/47605c6357df225e3fd20b8143adf1e9228e2b44)

Bilingual documentation, product metadata, XML and source provenance validated.
Missing InitialShield.

**unit** · 2/2 passed. Exit code 0.

- Passed · `Shield.Tests.RulesTests.ReviewerMustBeIndependentAndReturnRequiresReason`
- Passed · `Shield.Tests.RulesTests.ScopeAndDate`

http · no completed run recorded.

## Remaining checks

Re-run on the integrated head. Complete architecture, both web builds, live bilingual browser journeys, backup and restore, load tests and release verification. See [release scope](FEATURE-MATRIX.md).

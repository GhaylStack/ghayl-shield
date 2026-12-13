"""Fail closed when generated source or focused test evidence is missing."""
from pathlib import Path
from xml.etree import ElementTree
import json
import sys


def require(condition, message):
    if not condition:
        raise SystemExit(message)


def required(path):
    file = Path(path)
    require(file.is_file() and file.stat().st_size, f"Missing {path}")
    return file


def passed_tests(project):
    xml = ElementTree.parse(required(f"TestResults/{project}.trx"))
    methods = {}
    for test in xml.findall(".//{*}UnitTest"):
        method = test.find("{*}TestMethod")
        if method is not None:
            methods[test.get("id")] = method.get("className", "").split(",")[0] + "." + method.get("name", "")
    tests = [r.get("testName", "") + " " + methods.get(r.get("testId"), "")
             for r in xml.findall(".//{*}UnitTestResult") if r.get("outcome") == "Passed"]
    require(tests, f"No passing tests in {project}")
    print(f"{project} reports {len(tests)} passing results")
    return tests


product = json.loads(required("product.json").read_text(encoding='utf-8'))
key = product["slug"].removeprefix("ghayl-")
name = key.capitalize()
project = product["project"]
workflow = key in {"flow", "docs", "studio"}
workspace = key in {"projects", "geo"}
require(workflow or workspace or key in {"shield", "insight", "assets"}, "Unknown product")
require(project == "Ghayl" + name and product["route"] == "/" + key, "Wrong product metadata")
module = "Workflows" if workflow else name
unit = module + ".Tests"
require(product["unit_project"] == unit, "Incorrect unit project")
if workflow:
    match = "WorkflowTests." + name + "_"
    spec = f"tests/workflows/{key}.spec.ts"
    unit_class = {"flow": "PurchaseTests", "docs": "LetterTests", "studio": "IntakeTests"}[key]
elif workspace:
    match = name + "WorkspaceHttpTests"
    spec = f"tests/{key}/workspace.spec.ts"
    unit_class = "WorkspaceTests"
else:
    match = "ProductBoundaryTests"
    spec = f"tests/{key}/records.spec.ts"
    unit_class = "RulesTests"
require(product["integration_filter"] == "FullyQualifiedName~" + match, "Wrong integration selector")
require(product["e2e_test"] == spec, "Wrong browser selector")
required("clients/dashboard/" + spec)
required(f"src/Tests/{unit}/{unit_class}.cs")
required(f"clients/dashboard/src/pages/{key}/page.tsx" if workflow or workspace
         else f"clients/dashboard/src/pages/{key}.tsx")
test_dir = Path("src/Tests/Integration.Tests/Tests") / module
required(test_dir / (name + "RecordTests.cs" if workflow else match + ".cs"))
marker = json.loads(required(".ghayl-foundation.json").read_text(encoding='utf-8'))
require(marker["project"] == project and marker["source_commit"] == product["foundation"]["commit"]
        == "8de49efb83121816f5842628946ce6a6096fc94b", "Foundation provenance mismatch")
required(f"src/Tests/{unit}/{unit}.csproj")
require(f'Tests/{unit}/{unit}.csproj' in required(f"src/{project}.slnx").read_text(encoding='utf-8'), "Missing unit project")
migration_dir = Path("src/Host") / f"{project}.Migrations.PostgreSQL" / module
migration = "Product" + name + "Records" if workflow else "Initial" + module
require(any(migration_dir.glob("*_" + migration + ".cs")), f"Missing {migration}")
required(migration_dir / (module + "DbContextModelSnapshot.cs"))
print(f"Verified {project} source, migration and test selection")
if "--results" in sys.argv:
    passed_tests("Architecture.Tests")
    require(any(unit_class + "." in t for t in passed_tests(unit)), "No passing product unit test")
    http = passed_tests("Integration.Tests")
    require(any(match in t for t in http), "No passing product integration test")

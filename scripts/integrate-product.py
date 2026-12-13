"""Apply the product overlay after creating a detached application."""
import json
from pathlib import Path

module = "Shield"
slug = "shield"
app = "GhaylShield"
dashboard = Path("clients/dashboard/src")


def insert(path, anchor, line):
    source = path.read_text(encoding="utf-8-sig")
    if line in source:
        return
    if source.count(anchor) != 1:
        raise RuntimeError(f"Unexpected template in {path}: {anchor}")
    path.write_text(source.replace(anchor, line + "\n" + anchor), encoding="utf-8")


for name in ["Api", "DbMigrator", "Migrations.PostgreSQL"]:
    project = f"{app}.{name}"
    base = Path("src/Host") / project
    csproj = base / f"{project}.csproj"
    for suffix in ([""] if name.startswith("Migrations") else ["", ".Contracts"]):
        ref = f"Modules.{module}{suffix}"
        insert(csproj, "</Project>", f'  <ItemGroup><ProjectReference Include="../../Modules/{module}/{ref}/{ref}.csproj" /></ItemGroup>')
    if name.startswith("Migrations"):
        continue
    api = base / "Program.cs"
    for token in ["Contracts.CatalogContractsMarker", "CatalogModule"]:
        old = f"        typeof({app}.Modules.Catalog." + token + "),"
        insert(api, old, old.replace("Catalog", module))
    insert(api, "    typeof(CatalogModule).Assembly,",
           f"    typeof({app}.Modules.{module}.{module}Module).Assembly,")

src = Path("src")
insert(src / "Tests/Architecture.Tests/Architecture.Tests.csproj", "</Project>",
       f'  <ItemGroup><ProjectReference Include="../../Modules/{module}/Modules.{module}/Modules.{module}.csproj" /></ItemGroup>')
solution = src / f"{app}.slnx"
insert(solution, "</Solution>", f'''  <Folder Name="/Modules/{module}/">
    <Project Path="Modules/{module}/Modules.{module}.Contracts/Modules.{module}.Contracts.csproj" />
    <Project Path="Modules/{module}/Modules.{module}/Modules.{module}.csproj" />
  </Folder>''')
insert(solution, '</Solution>', f'  <Project Path="Tests/{module}.Tests/{module}.Tests.csproj" />')

routes = dashboard / "routes.tsx"
insert(routes, 'const BrandsPage = lazyNamed', f'const {module}Page = lazyNamed(() => import("@/pages/{slug}"), "{module}Page");')
insert(routes, '          { index: true, element: withSuspense(<OverviewPage />) },',
       f'          {{ path: "{slug}", element: withSuspense(<{module}Page />) }},')
insert(dashboard / "components/layout/nav-data.ts", '  { to: "/", labelKey: "nav.overview", icon: LayoutDashboard },',
       f'  {{ to: "/{slug}", labelKey: "product.title", icon: {dict(Shield="ShieldCheck", Assets="Package", Insight="Activity")[module]}, perm: "Permissions.{module}.Records.View" }},')
for locale in ["ar-OM", "en-US"]:
    path = dashboard / "locales" / locale / "common.json"
    content = json.loads(path.read_text(encoding="utf-8-sig"))
    content.update(json.loads((Path("scripts") / f"{locale}.json").read_text(encoding="utf-8")))
    path.write_text(json.dumps(content, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

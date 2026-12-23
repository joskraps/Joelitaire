# Third-party notices and asset provenance

Joelitaire-owned source code and assets are all rights reserved under [LICENSE](LICENSE). Third-party materials retain their applicable licenses.

## Dependency inventory

The dependency review covers the resolved packages for the entire Joelitaire solution, the two repository .NET tools, and both npm lockfiles. It includes transitive, development and test dependencies and the optional npm packages for other operating systems. NuGet versions are from the restored project assets and published dependency manifests. npm versions are from the lockfiles and matching installed packages or integrity-verified registry archives.

| Inventory and license texts | Reviewed package entries | Distribution |
| --- | ---: | --- |
| [NuGet runtime](licenses/nuget-runtime-notices.txt) | 97 unique package versions | Linux API and DbMigrator publish output and container images |
| [NuGet development](licenses/nuget-development-notices.txt) | 159 additional unique package versions | Source repository |
| [npm web](src/web/public/licenses/npm-dependencies.txt) | 286 lock entries, including 62 application dependency entries | Web build under `/licenses/npm-dependencies.txt` |
| [npm end-to-end tests](licenses/npm-e2e-notices.txt) | 39 lock entries | Source repository |

The notices preserve license terms, package copyright declarations and available upstream third-party notices. Identical text is listed once within each inventory, with the applicable packages identified. Package-specific notices are included even when the package declares a standard license. The API and DbMigrator include the runtime notice in `licenses/nuget-runtime-notices.txt` in their normal publish output. The Vite public directory carries the web notice alongside the frontend assets.

### Commercial-use and redistribution review

- **Hangfire 1.8.25** (`Hangfire.AspNetCore`, `Hangfire.Core`, `Hangfire.NetCore`, `Hangfire.SqlServer`) is dual-licensed under LGPL v3 or later and an optional commercial license. The installed open-source packages support commercial and proprietary applications without a paid subscription under the LGPL terms. No Pro or Ace packages were found. Joelitaire references the libraries as separate assemblies without modifying them. If the API or migrator binaries or images are delivered to external recipients, LGPL/GPL distribution conditions apply, including the appropriate source availability and library replacement rights. The notice includes the exact [v1.8.25 source release](https://github.com/HangfireIO/Hangfire/tree/v1.8.25), license texts and upstream notices. [Hangfire license terms](https://www.hangfire.io/licensing.html) and [pricing](https://www.hangfire.io/pricing).
- **Microsoft.Data.SqlClient.SNI.runtime 6.0.2 and 6.0.4** remain in the Windows development and restore inventory under Microsoft software license terms. The Linux release publishes architecture-specific managed SQL transport and excludes these Windows native libraries and their manifest entries. Container builds enforce that exclusion. Any future Windows binary distribution would require review of the applicable Microsoft redistribution terms. [6.0.2 package](https://www.nuget.org/packages/Microsoft.Data.SqlClient.SNI.runtime/6.0.2) and [6.0.4 package](https://www.nuget.org/packages/Microsoft.Data.SqlClient.SNI.runtime/6.0.4).
- **Microsoft.Identity.Client.NativeInterop and Broker** have been removed from the resolved dependency graph by upgrading `Microsoft.Data.SqlClient` to 7.0.4. Azure Entra authentication now requires a separate optional extension. The current SQL authentication configuration is supported by the MIT-licensed core driver. Review the extension and its dependencies before adopting Entra authentication. [SqlClient 7.0.4](https://www.nuget.org/packages/Microsoft.Data.SqlClient/7.0.4) and [Microsoft release notes](https://learn.microsoft.com/en-us/sql/connect/ado-net/microsoft-data-sql-client-release-notes).
- **Lightning CSS 1.33.0** and its eleven platform packages use MPL 2.0. They appear only in the web development/build dependency graph. Commercial use is permitted, and MPL source availability conditions apply if the library itself is redistributed. The production web build ships generated CSS with no Lightning CSS executable or native binding. [Upstream license](https://github.com/parcel-bundler/lightningcss/blob/master/LICENSE) and [Mozilla's MPL FAQ](https://www.mozilla.org/en-US/MPL/2.0/FAQ/).
- Remaining package license declarations consist of permissive licenses and the previously reviewed OFL for Geist. No package with an AGPL-only, GPL-only, noncommercial-only or per-user paid license declaration was identified. Bundled third-party notices can contain licenses for upstream subcomponents and are included as supplied by their distributors.

Joelitaire is intended to operate as an Azure-hosted service with private Linux server images. No mandatory paid third-party library license was identified for that use. Retaining Hangfire under the LGPL is consistent with this deployment model. Reassess external server binary or image distribution before offering it. Separately deployed database, cache, container base images, browser binaries downloaded by Playwright, and hosted services are governed by their own licenses and service terms. Select production service plans appropriate for commercial use and keep development-only SQL Server editions confined to development and testing.

### npm attribution evidence

The runtime dependency `react-remove-scroll-bar` was updated to 2.3.9. Its registry gitHead identifies the upstream release commit containing the complete MIT license and copyright notice. The web inventory includes that exact notice. The upstream license copies for `@open-draft/deferred-promise` and `@tybys/wasm-util` also remain in the inventory.

Four development/test packages omit standalone license files in both their released archives and release source trees. Their exact release tags establish MIT and identify the declared authors (`stackback`, `strict-event-emitter`, `@teppeis/multimaps`) or release source contributors (`is-node-process`). The inventories record the immutable release references, available attribution and standard MIT text. No separate release copyright notice was published for these four packages; the reproduced attribution is identified as release metadata or source history. The embedded V8 BSD-3-Clause notice in `stackback` remains preserved.

The development-only Aspire dependency on YamlDotNet has been resolved to 18.1.2, which addresses CVE-2026-142212. Its MIT license is recorded from the exact upstream package source commit.

For future dependency updates, restore .NET projects and tools, install the npm lockfiles, review newly resolved package versions and license files, update the four inventories and retain the notices in the application build outputs.

## Other assets

## Geist

- Package: [`@fontsource-variable/geist` 5.3.1](https://www.npmjs.com/package/@fontsource-variable/geist/v/5.3.1), as recorded in `src/web/package-lock.json`.
- Font source: [Vercel Geist](https://github.com/vercel/geist-font), distributed by [Fontsource](https://fontsource.org/fonts/geist).
- Copyright: 2024 The Geist Project Authors.
- License: SIL Open Font License 1.1. The complete notice from the locked package is preserved in [geist-OFL-1.1.txt](src/web/public/licenses/geist-OFL-1.1.txt).
- Distribution: `src/web/src/main.tsx` imports the self-hosted font. Vite copies the license to `dist/licenses/geist-OFL-1.1.txt`, which is included in the production web image and served at `/licenses/geist-OFL-1.1.txt`. When updating Geist, check the new package's notice and update the public copy if needed.

## shadcn/ui agent skill branding images

The images were introduced with the agent skill in Joelitaire commit `2caa94b`. Both files exactly match Git blobs in the [official shadcn/ui skill assets](https://github.com/shadcn-ui/ui/tree/b37b8de86abf8da35698ac8a0249118959330ed6/skills/shadcn/assets).

| Repository asset | Upstream Git blob |
| --- | --- |
| `.agents/skills/shadcn/assets/shadcn-small.png` | `547154b97f2298335159c23eec1dac0d147a1246` |
| `.agents/skills/shadcn/assets/shadcn.png` | `b7b6814acc25073e5f48099b1fd3f70c47bfb1c3` |

Copyright (c) 2023 shadcn. The upstream repository uses the [MIT License](https://github.com/shadcn-ui/ui/blob/b37b8de86abf8da35698ac8a0249118959330ed6/LICENSE.md). The complete copyright and permission notice is preserved in [shadcn-MIT.txt](licenses/shadcn-MIT.txt).

The images identify the upstream shadcn/ui development skill. Its configuration references them under `.agents/skills/shadcn`; they are outside the production web build. They are used solely for identification of the skill. The MIT notice grants copyright permissions under its terms. The mark remains associated with its respective owner, and Joelitaire claims no endorsement or trademark rights in it.

## Joelitaire application icons

The project owner confirmed that Codex created the icons specifically for Joelitaire. Joelitaire commit `173e64d` introduced these four files together under `src/web/public/icons/`.

- `joelitaire.svg` contains two rounded rectangles, a diamond and a solid background, expressed directly in SVG without external resources.
- `apple-touch-icon.png`, `joelitaire-192.png` and `joelitaire-512.png` are the 180-, 192- and 512-pixel PNG versions. Their dimensions, design colors and lack of external attribution metadata were verified locally.

No third-party asset or license notice was identified for these icons.

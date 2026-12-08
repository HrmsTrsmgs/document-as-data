# DocumentAsData project instructions

## Purpose

Build a C#/.NET library others can build, test, use and review. Read and write Word documents as named structured data, abstracting low-level Open XML SDK details. Favor concise client code, localized changes, distinct responsibilities, clear dependencies, accessible and testable public APIs, automated behavior tests and a README explaining purpose, use and limits. Exclude business-specific forms, DTOs, datasets and inference.

## Relationship to SpreadsheetAsData

Consult the corresponding SpreadsheetAsData implementation and policies when considering public APIs, collections, names, tests, documentation and packaging. Use its actual APIs and tests as the starting point and adapt one at a time. Explain Word-specific reasons or new-project reasons for differences.

Likewise inspect its code generator and adapt features naturally matching named document items. Do not blindly port generation for worksheets, tables, rows or columns, Ruby support, dependency versions or provisional implementations. A general facility generating document-specific consumer types is distinct from embedding a business-specific DTO in the library.

## Porting with TDD

Follow the shared skill selected in AGENTS for coordinating isolated stages and handoffs, or the [bundled workflow](tdd-context/run.md) if unavailable. Keep these port-specific checks without adding lead AI reviews or approval gates between stages. Honor explicit requests for case-by-case approval.

1. Start with one existing SpreadsheetAsData test and identify the behavior observed by the consumer. Port it to a minimal Word-document Red only where a natural counterpart exists. Omit tests specific to cells, ranges, worksheets or tables with no Word equivalent. Preserve the observation without mechanical code substitution or invented abstractions.
2. Activate one concrete case at a time following the common Red process. When the user asks to review multiple specifications, keep the other cases skipped. When they ask for case-by-case confirmation, show exactly one source test, proposed Word interpretation and decision to port or omit before each Red. Do not batch multiple candidate tests, even those with no counterpart.
3. Report the source test and the adaptation. Verify its intended failure, then make only that Red pass. Follow the current user request and selected workflow at Red → Green and Green → next Red. Get confirmation at each boundary if requested for each case.
4. In Refactor follow the selected instructions to assess internal design, correctness and missing logic. Review every time and refactor code only when useful, preserving observable behavior. Complete one Red/Green/Refactor cycle before choosing the next source test.
5. Add future public APIs or multiple Skip tests in advance only when the user explicitly requests reviewing multiple specifications together. Keep all tests compilable, including skipped tests. When compilation needs a public API, supply the smallest stub, normally throwing `NotImplementedException`. Empty collections, defaults or temporary success must not accidentally pass future expectations.

## Design and public API

Use `docs/design-v0.1.md` only for purpose and scope, excluding its public API proposals. Initially expose `MergeFields` and `ContentControls` separately. Preserve their distinct meanings and lifecycles and avoid a common `Fields` abstraction. Keep Open XML SDK types out of the public API by default. Avoid paragraph, table, page or line numbers as primary identifiers.

Check reasons and impact before changing public APIs, dependencies, build or storage. Show API proposals as consumer-side Red tests when practical so names and usage can be reviewed. Future ODT support is insufficient reason for extra v0.1 abstractions.

## Initial scope

Open DOCX. Enumerate main-body MERGEFIELDs, find them by name and write values. Handle simple fields and the complex fields normally emitted by Word. Enumerate main-body Content Controls, find them by Tag and read/write their values. Specify duplicate-name behavior in tests before implementation. Save edits to a separate DOCX. Start with simple body cases and treat tables, headers, footers and nesting as separate Green increments.

## Out of scope

Exclude PDF rendering and layout calculation, Content Control removal/unwrapping, converting MERGEFIELDs to plain text, document layout editing, OCR, natural-language or free-text inference and automation of Word or LibreOffice. Do not preimplement these as helpers.

## Open XML SDK and DOCX

Verify the exact SDK version, APIs, types, element structure and save behavior with official documentation, the referenced package, compiler, IDE or observed output. Reopen saved DOCX files and verify values, field structure, Content Controls and Tags. Compiling alone is insufficient. Use Open XML Validator when relevant. Do not delete or regenerate unknown elements, formatting, runs or properties indiscriminately. Test ownership, disposal and save timing for files, streams and WordprocessingDocument.

## Fixtures

Keep each DOCX minimal for the behavior under test. Separate generated fixtures from Word-generated files. Use minimal builders for XML-only behavior, and fixed fixtures with known provenance and purpose when testing Word-specific output. Distinguish OOXML noise produced by opening and saving in Word from a specification change. Check a binary's reason, size and contents before committing.

## README and releases

Start with purpose and a minimal usage example. Show the difference from working with the Open XML SDK directly. Prepare the NuGet package, API docs and examples as separate work items after the central APIs reach Green.

## Text normalization

For each edited text unit, before reviewing in Visual Studio and again before committing, normalize only the changed files with repository-relative paths, e.g. `./scripts/Normalize-ChangedTextFiles.ps1 -Path @('README.md', 'docs/ai-instructions/common.md')`. Use `-Check` for inspection only. Remove mixed BOM/line endings and inspect the resulting diff. Check purpose and size of excluded files such as binaries before including them.

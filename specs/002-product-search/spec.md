# Search the product catalog

## Intent and scope

A customer browsing Products can find an item by a fragment of its name or description. The catalog service owns product data. The Products page filters the list it already received from the authenticated catalog client.

## Contract

On `/products`, typing in **Search products** immediately filters the table. Compare the trimmed query as a literal substring using ordinal, case-insensitive matching. Preserve the order in which the catalog supplied the rows. Search state belongs to the current page visit. Typing and clearing require no additional catalog calls or durable writes.

## Acceptance scenarios

| ID | Given | When | Then |
| --- | --- | --- | --- |
| CAT-01 | A populated catalog | Enter mixed-case text with surrounding spaces | Show rows whose name or description contains the trimmed text, in catalog order. |
| CAT-02 | An active search | Click Clear or enter whitespace only | Show the complete list again without fetching it. |
| CAT-03 | A populated catalog | Enter a query with no matches | Announce that no products match and offer Clear. An empty catalog shows “No products yet.” |
| CAT-04 | An active search | Add a matching product successfully | Keep the query and apply it to the refreshed catalog, including the new product. |

## Implementation and verification

1. Add a labeled search field and Clear button to the Products page.
2. Derive visible rows from the current product list on render so the existing create-and-reload flow respects the search.
3. Exercise input, clearing, empty states and product creation through the rendered page in [ProductSearchTests](../../AspireMatrix.Tests/ProductSearchTests.cs). The tests supply catalog responses in memory and count HTTP requests.

From the solution root with the .NET 10 SDK, run `dotnet run --project AspireMatrix.Tests -- --filter-class AspireMatrix.Tests.ProductSearchTests`.

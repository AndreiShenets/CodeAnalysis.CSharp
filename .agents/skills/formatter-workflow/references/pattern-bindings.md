# Pattern bindings

Mappings from [common rules](common-rules.md) to syntax owners. Record applicability and pattern parameters here; detailed behavior remains in the owning tests. A confirmed binding does not imply implemented support or approval of a prepared test diff. Unlisted syntax retains its existing contract.

## Braced-body placement

| Syntax scope | Binding |
| --- | --- |
| Every `BlockSyntax` host | Any statements require body separation. Header/body multiline shape and shared comment placement also require separation. The host owns placement, without host-specific exceptions. |
| Declaration-owned braced bodies | Apply the same pattern with direct entries in place of statements, except where an explicit compact-layout binding permits inline contents. |
| `EnumDeclarationSyntax` | Permit compact nonempty bodies under the compact expansion threshold below. Multiline header/body layouts remain multiline with chopped members. Attribute-only multiline layout does not itself make the header/body multiline. |

## Compact expansion threshold

| Syntax scope | Entry count | Local length | Measurement |
| --- | --- | --- | --- |
| `EnumDeclarationSyntax` (`EnumDeclaration`) | Direct members; threshold 3 | Threshold 50 | First same-line declaration attribute, otherwise first header token, through the closing brace and optional semicolon. Include internal spacing/comments; exclude indentation and exterior trailing comments. Use the shared character-width convention. |

Both thresholds must be exceeded for this local trigger. Maximum line width still includes indentation and trailing comments and applies independently, after eligible attribute exterior width reduction. These thresholds are fixed, not settings.

Enum decision source: issue #180. Coverage: `tests/CodeAnalysis.CSharp.Tests/Syntax/EnumDeclaration/`. Confirm each additional syntax-family binding with the human before extending this pattern.

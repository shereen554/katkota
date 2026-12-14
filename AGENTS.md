# Project requirements and user preferences

- Before modifying code, read `ARCHITECTURE.md` and preserve its dependency direction and layer responsibilities. Keep controllers thin; add behavior through Application use cases and Infrastructure adapters.

- This project is .NET backend API only. Do not add frontend pages or UI unless the user explicitly changes this scope.
- Business reference supplied by the user:
  https://app.notion.com/p/Ecommerce-Business-Product-Requirements-3dffabe142b081778460eb1506e87f13
- Before implementing a business change, consult the relevant requirements in that Notion page and compare with existing code. If access is unavailable, state that limitation; do not claim the requirements were verified.
- Alert the user to duplicate functionality, conflicts, or requests outside the documented MVP. Extend existing APIs instead of implementing duplicate features.
- Explicit user instructions take precedence over the document. Explain discrepancies rather than silently reverting previously requested features or silently changing the business document.
- See BUSINESS_REVIEW.md for the 2026-09-18 comparison. It is a dated review, not a substitute for the living Notion requirements.

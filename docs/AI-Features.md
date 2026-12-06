# AI Family Assistant

Kinship includes an optional AI assistant for family-history questions, biography drafts, family summaries, missing-information suggestions, record consistency reviews, and story translation.

## Configure the provider

AI is disabled until a provider API key is configured on the API server. The default integration uses an OpenAI-compatible Chat Completions endpoint.

Set these environment variables in the API deployment (never in the React application's `.env` file):

| Variable | Required | Default |
| --- | --- | --- |
| `AI__ApiKey` | Yes | — |
| `AI__Endpoint` | No | `https://api.openai.com/v1/chat/completions` |
| `AI__Model` | No | `gpt-4o-mini` |

For local development, use .NET user-secrets:

```powershell
dotnet user-secrets set "AI:ApiKey" "your-provider-api-key" --project backend/FamilyTree.API
```

For Docker or hosted deployments, inject `AI__ApiKey` from the platform's secret manager. Do not commit provider credentials or put them in `VITE_*` variables. A compatible provider can be used by setting `AI__Endpoint` and `AI__Model`; non-loopback provider endpoints must use HTTPS.

## Use the assistant

Sign in, open **Tools → AI Family Assistant**, and select a family you can access. Choose a task and submit a question, biography request, summary, record review, missing-information request, or text to translate.

The page gathers the selected family's visible member profiles and recorded events using the existing authenticated API endpoints. The assistant request is separately protected by the family-access filter and requires access to the selected family. The API key remains on the server.

## Privacy and limitations

- AI requests send the selected family context (member names, recorded dates/places, biographies, occupations, education, and family events) to the configured AI provider. Do not enable this feature unless the provider and your data-handling terms are acceptable for your family.
- The assistant does not automatically include documents, private media, contact details, or credentials.
- Provider responses are generated suggestions, not verified genealogical facts. Check dates and relationships against original records.
- The assistant never writes AI output back to family records. Users must review and copy any text they want to preserve.
- Provider availability, pricing, retention, and regional processing depend on the configured provider and its account terms.
- Requests are authenticated, family-scoped, size-limited, and subject to the API's existing rate limiter. The API does not log prompt or response content intentionally.

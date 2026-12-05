# Web application

The web client is a React 19 and TypeScript application built with Vite and Material UI. It includes family-tree visualization, member and relationship management, timeline and calendar views, maps, search, reports, document and media screens, sharing, and administration.

## Requirements

- Node.js 20 or later
- npm
- A running Family Tree API

## Install and run

From this directory:

```powershell
npm ci
$env:VITE_API_BASE_URL = "https://localhost:56082/api/v1.0"
npm run dev
```

Open [http://localhost:5173](http://localhost:5173). The default API URL is `https://localhost:56082/api/v1.0`, matching the API's local launch profile. If the API uses another address, set `VITE_API_BASE_URL` to that browser-accessible API base before starting Vite.

For the API running in Docker Compose, use:

```powershell
$env:VITE_API_BASE_URL = "http://localhost:5000/api/v1.0"
npm run dev
```

Vite embeds this value at build time. It must be set in the environment before `npm run build` as well when creating a production build; changing a container's runtime environment does not change an already-built bundle.

## Build and preview

```powershell
npm run build
npm run preview
```

`npm run build` runs the TypeScript project build and produces static files in `dist/`. `npm run preview` serves that build locally.

## Project layout

- `src/pages/` — route-level screens
- `src/components/` — shared UI components
- `src/services/` — API clients and service helpers
- `src/store/` — Redux state
- `src/app/theme.ts` and `src/styles.css` — shared design system

See the [root README](../../../README.md) for the full-stack setup and the [system documentation](../../../docs/System-Documentation.md) for feature details.

# ShopFlow web

Standalone Angular storefront for ShopFlow. The API URL and mock switch are loaded at runtime from `public/assets/config.json`, so the same build can target a mock API or the gateway.

## Run locally

```powershell
npm ci
npm start
```

Open `http://localhost:4200`. The included MSW handlers provide the identity, catalog, and order APIs. Use `demo@shopflow.local` / `demo123`, or register a new account. Mock users and orders are stored in browser local storage.

To use a real gateway, set `enableMocks` to `false` in `public/assets/config.json` and set `apiBaseUrl` to the gateway URL before serving the app.

## Verify and containerize

```powershell
npm test -- --watch=false
npm run build
docker build -t shopflow-web .
docker run --rm -p 8080:8080 shopflow-web
```

The Nginx image serves the SPA on port 8080 and falls back to `index.html` for client-side routes. `/api/` is forwarded to the Compose service named `gateway` when mocks are disabled.

This project was generated using [Angular CLI](https://github.com/angular/angular-cli) version 22.2.7.

## Development server

To start a local development server, run:

```bash
ng serve
```

Once the server is running, open your browser and navigate to `http://localhost:4200/`. The application will automatically reload whenever you modify any of the source files.

## Code scaffolding

Angular CLI includes powerful code scaffolding tools. To generate a new component, run:

```bash
ng generate component component-name
```

For a complete list of available schematics (such as `components`, `directives`, or `pipes`), run:

```bash
ng generate --help
```

## Building

To build the project run:

```bash
ng build
```

This will compile your project and store the build artifacts in the `dist/` directory. By default, the production build optimizes your application for performance and speed.

## Running unit tests

To execute unit tests with the [Vitest](https://vitest.dev/) test runner, use the following command:

```bash
ng test
```

## Running end-to-end tests

For end-to-end (e2e) testing, run:

```bash
ng e2e
```

Angular CLI does not come with an end-to-end testing framework by default. You can choose one that suits your needs.

## Additional Resources

For more information on using the Angular CLI, including detailed command references, visit the [Angular CLI Overview and Command Reference](https://angular.dev/tools/cli) page.

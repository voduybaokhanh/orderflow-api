# OrderFlow web (Angular 17)

Standalone components, signals, reactive forms, lazy routes, JWT interceptor + guards.

- Dev: `npm ci && npx ng serve` (proxies `/api` and `/health` to `http://localhost:8080`, see `proxy.conf.json`)
- Unit tests: `npx ng test --watch=false --browsers=ChromeHeadlessCI` (needs Chrome/Chromium; set `CHROME_BIN`)
- Prod image: `docker build -t orderflow-web .` (nginx, non-root, proxies `/api` to host `api:8080`)

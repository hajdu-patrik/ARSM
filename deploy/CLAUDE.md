# Deploy Rules

## Scope

- Applies to `deploy/**`: `api.Dockerfile`, `web.Dockerfile`, `nginx/`, `gate/` and `extract-csp.mjs`.

## Core Rules

- Secrets never enter the tree: the real values live in the gitignored root `.env`, and only `*.example`
  placeholders are tracked.
- Nothing is deployed (owner decision, 2026-12-23): the student credit expired, production was shut down and the Azure
  kit was removed; commit `a5dcb4e` is the last one that holds it.
- One host name serves the WebUI and the API because the CSRF cookie is host-only: the API has no public ingress,
  Nginx is the single entry and the gate sits in front of it.
- The API runs one replica at most (its rate limiter is in-process).
- The client address chain (the front proxy, gate, Nginx `real_ip`, the API's `ForwardedHeaders` with
  `ForwardLimit=2`) changes only as a whole.
- `nginx/default.conf.template`: regex locations match in file order, so a narrow API route goes above the
  catch-all; the directives the locations share live in `api-proxy.conf`.
- The gate has one code base, `gate/`: with `GATE_MODE=azure` it is a sidecar in front of Nginx (its tunnel mode served the removed local test kit). Its
  Node major stays equal to the one in `web.Dockerfile`.

## Validation

- Nothing in CI builds these files: rehearse an image or Nginx change locally.
- A change to the setup also updates `README.md` and `README(HU).md`.

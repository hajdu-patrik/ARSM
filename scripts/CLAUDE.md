# Scripts Rules

## Scope

- Applies to `scripts/**`.
- Primary owner: Zsombor.
- Architecture escalation: Patrik.

## Mandatory Rules

- Keep scripts safe, deterministic, and automation-focused.
- Prefer Python for cross-platform automation unless shell is clearly simpler.
- Use env/config-driven values; never hardcode secrets, credentials, or local-only hosts.
- Never print sensitive values to stdout/stderr.
- Keep one clear responsibility per script.
- Any destructive behavior must be explicit, documented, and guarded.
- Expose clear usage (`--help` or equivalent), actionable errors, and stable exit codes.

## Current Scripts

- `run-local-test-suite.py`: canonical local test runner (`all|playwright|http|sql`). Behaviour that
  HTTPYAC cannot express is registered in `PYTHON_HTTP_CHECKS` (profile picture upload, appointment SSE,
  quote line cap, quote PDF, quote number, parallel write race, catalog write race, appointment race, quote accept race, mechanic removal race, live update events, refresh replay window, session revocation, profile picture live updates) rather than invoked separately; each
  entry reports under its own key in the sanitized summary. Every captured line passes the sanitizer first: loaded secret values, Postgres URIs,
  secret-shaped assignments and secret-named JSON fields (cookie, set-cookie, accessToken and friends) are
  replaced, and local paths are masked. `tests/API/_setup/*.http` runs as its own HTTPYAC command before the
  full suite (httpyac file order is not stable, and a fresh database has no plain test mechanic and no shared fixtures yet);
  `setupPassed` reports it. HTTPYAC runs with `--output short --filter only-failed`, and every
  failed request is listed under `failedHttpRequests` (file, line, title, actual status - never bodies or
  headers); a regex fallback in `httpyac_summary.py` still finds them when the sanitizer breaks the JSON.
  The Playwright target passes `ARSM_E2E_SPECS` (space-separated spec paths, set by
  `select-e2e-specs.py --run`) through to `npm run e2e --`, and defaults `PLAYWRIGHT_WORKERS` to 3.
- `migrate-profile-pictures-to-object-storage.py`: verifies every stored profile-picture object key
  resolves to a real object in object storage. Reuses the runner's secret loading and output
  masking, and delegates the actual check to the API project's `--migrate-profile-pictures`
  entrypoint so verification reads the bucket the same way the serving path does. `--verify` is
  accepted for backwards compatibility; verification runs either way. Read-only: touches neither
  the database nor the bucket. Report: `tests/.artifacts/profile-picture-migration-summary.json`.
- `validate.py`: the deterministic validation gate that replaced the LLM `validate` stage. Scoped to the
  diff against `--base` (default `HEAD`, untracked files included) or the whole tree with `--all`; stages:
  size (source > 500, test > 250, C# type > 300 lines; migrations and designer files excluded), shadows
  (the WebUI no-shadow invariant; Tailwind `ring-*` utilities count as shadows because they render as
  `box-shadow`, bare `ring` only behind a variant prefix such as `focus:ring`), frontend (`tsc -b --noEmit`
  + eslint on the changed files), backend (`dotnet build`), and security (`npm audit fix` + `npm audit
  --audit-level=high` + `npm audit signatures`, `dotnet list package --vulnerable --include-transitive`)
  only when a manifest or lockfile changed or with `--security`.
  Exit 0 pass, 1 fail, 2 git error; report `tests/.artifacts/validate-summary.json`. Timeout per command:
  `ARSM_VALIDATE_TIMEOUT_SECONDS` (default 300).
- `pre-push.py` (helpers in `scripts/prepush/`): the local pre-push gate run by `.githooks/pre-push`
  (install: `git config core.hooksPath .githooks`; the hook runs every stage, e2e included, which runs
  only the affected specs and nothing without a WebUI change; owner decision, 2026-11-28, replacing the 2026-11-27 one). Usage:
  `python scripts/pre-push.py [--skip-e2e] [--skip-api-suites] [--only <validate|backend|frontend|e2e|api-suites>]`.
  Stages, fail fast: validate (`validate.py --all --security`), backend (the tests/Scripts unittest suite, locked restore, build, test, EF
  pending-model check), frontend (`npm ci` only when `node_modules` is missing or an installed entry of its hidden
  `node_modules/.package-lock.json` differs from `package-lock.json` (`prepush/frontend.py` `needs_install`; lock-only optional or
  platform-specific entries are fine), then `npm audit signatures`, tsc, lint, build, `playwright test --list` and
  `npm audit --audit-level=high`), e2e (`select-e2e-specs.py --run`, diffed against the upstream ref), api-suites
  (`run-local-test-suite.py http sql` on throwaway `arsm-prepush-postgres` (port 15432) and
  `arsm-prepush-s3` (port 19000), with the API on its own `https://localhost:15200`, local secrets; always
  cleaned up). These ports sit below the Windows dynamic range (49152+), where outbound sockets once took the
  old 59000, and apart from the dev stack, so the gate runs beside a running AppHost. The suites run in-process so
  `.secrets` cannot override the throwaway stack; the stage needs `ARSM_TEST_ADMIN_EMAIL` and
  `ARSM_TEST_ADMIN_PASSWORD` in the local secrets, and aborts on a Bootstrap section in
  `appsettings.Local.json` and on an in-use gate API port. It never touches the dev database
  or `arsm-tunnel-*`. Prints a summary table; non-zero exit on failure. `git push --no-verify` is an
  exception only. The CI repo gate is `python scripts/validate.py --all --skip-build` followed by `python -m unittest discover -s tests/Scripts` (same job).
- `deploy-azure.py` (helpers in `scripts/azure_deploy/`): the manual, local production deploy to Azure, driven by
  the `ARSM_*` keys of the root `.env`. Usage: `python scripts/deploy-azure.py <subcommand> [--commit REF] [--dry-run] [--yes]`.
  Subcommands: `check` (validates the keys, min lengths, https public URL, enum names read from the C# files,
  distinctness from the teszt `GATE_TOKEN` (the prod admin may reuse the dev `ADMIN_*` login), the whole-number keys
  `ARSM_MONTHLY_BUDGET` (default 0 = no budget, above 0 needs `ARSM_ALERT_EMAIL`) and `ARSM_LOG_DAILY_QUOTA_GB`,
  `ARSM_POSTGRES_APP_PASSWORD` (required, secret, the Postgres password rules, must differ from `ARSM_POSTGRES_PASSWORD`), the mail keys `ARSM_MAIL_FROM` (address or `Name <address>`) and `ARSM_MAIL_REPLY_TO`, the optional `ARSM_MAIL_DOMAIN_LINKED` (`true`/`false`, default `false`, lower-cased for Bicep like the always-on flags), the az/docker/git
  tools, and one read-only `az provider show` per provider, always `Microsoft.KeyVault` (the DataProtection key vault) and,
  with `ARSM_ALERT_EMAIL` set, the guard-rail providers (`Microsoft.Insights`, plus `Microsoft.Consumption` for a budget);
  it only warns and is skipped without `az login`),
  `registry` (account set, resource group, `registry.bicep`, `az acr login`), `images` (`git archive` of the
  commit into a temp dir, then build and push `arsm-api`, `arsm-web` with `PUBLIC_URL`, `arsm-gate`, tag = first
  12 sha characters), `infra` (`main.bicep` + `main.bicepparam` in two phases: phase 1 as deployment `arsm-main-pre-apps`
  with `ARSM_DEPLOY_APPS=false`, no Container Apps; then it starts the job `arsm-migrate` (helper `scripts/azure_deploy/migration.py`)
  and polls its execution until `Succeeded`, while `Failed`/`Stopped`/`Degraded` or a 1200 s timeout fail the step with the apps
  untouched; then the full template as `arsm-main`, outputs printed; `--dry-run` prints the commands without polling; passes the
  managed certificate already issued for the public host so a redeploy keeps the custom domain), `dns` (static IP, asuid id and
  the exact Cloudflare DNS-only records), `bind-domain` (hostname add + bind, managed certificate, HTTP
  validation), `release` (registry, images, infra, dns). `images`, `infra` and `release` ask for confirmation
  unless `--yes`; `--dry-run` prints the commands without running them. Exit 0 ok, 1 failed step, 2 bad config or
  usage. Never printed: secret values (loaded values, Postgres URIs and secret-shaped assignments are masked in
  every line); az receives them only through the child process environment, docker and git never do, and the
  temp directory is removed in a `finally` block. Nothing deletes Azure resources.
- `ci-changes.py`: the `changes` job of both CI workflows. Prints `webui` and `backend` as `GITHUB_OUTPUT`
  lines for the diff from `--base` to HEAD; `repo-gate` needs none of them. The base is the last commit that workflow
  passed on, so a change whose run was cancelled or failed is still covered. Markdown, `docs/`, `deploy/`, `.claude/`,
  `.vscode/`, `.githooks/` and `tests/Scripts/` need no heavy job, a path without a rule needs all of them, and an empty
  or unknown base runs every job. A new top-level path therefore stays safe until it gets a rule in `PREFIX_GROUPS`.
- `select-e2e-specs.py`: maps the WebUI diff to the Playwright specs that cover it (`FEATURE_SPECS`,
  changed specs that still exist, and the specs that import a changed page object); Markdown files select nothing, and
  any other file outside those rules selects the full suite. Its diff uses `--no-renames`, so a moved file counts as a delete plus an add. Prints the selection (ALL, spec paths relative to `app/AutoService.WebUI`, or nothing), or runs it through the canonical runner with `--run`. CI uses that stdout from the `changes` job against the base sha as the `e2e_specs` output (empty skips the E2E job, ALL runs the full suite, a list goes to `ARSM_E2E_SPECS`). A new spec
  that covers a page folder joins that folder's tuple, otherwise only a full-suite change ever runs it. A rule
  hit under `src/` also selects the `accessibility` axe sweep, because it covers every route.

## Validation

- The scripts are covered by the stdlib unittest suite in tests/Scripts (no network, no az/docker/git push); run it with `python -m unittest discover -s tests/Scripts`.
- Validate script behavior from repository root when practical.
- If script behavior changes setup or test workflow, update both `README.md` and `README(HU).md`.

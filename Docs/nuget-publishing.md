# NuGet trusted publishing

TaskMonitor publishes through the manual `.github/workflows/publish.yml` workflow. It uses GitHub Actions OIDC and a one-hour NuGet API key; no long-lived NuGet secret is stored in the repository.

## One-time NuGet.org policy

In the package owner's NuGet.org account, open **Trusted Publishing** and create a GitHub policy with:

| Field | Value |
| --- | --- |
| Repository owner | `roubachof` |
| Repository | `Sharpnado.TaskMonitor` |
| Workflow file | `publish.yml` |
| Environment | Leave empty |
| Policy owner | The NuGet account owning `Sharpnado.TaskMonitor` |
| Scope | Push new packages and package versions |
| Package glob | `Sharpnado.TaskMonitor` |

The GitHub workflow runs without a protected environment because the workflow has a manual dispatch gate. A private repository policy can remain temporary for seven days until its first successful OIDC publication; a successful run activates the trusted policy permanently.

## Publish a release

1. Merge and publish the GitHub release/tag.
2. Open **Actions → Publish NuGet package → Run workflow**.
3. Enter the release tag, for example `v2.0.0`.
4. Confirm restore, build, all tests, and pack succeed before the OIDC login and push steps.

The workflow validates both `net10.0` and `net11.0` before it pushes. The NuGet login action exchanges a single-use GitHub OIDC token for a one-hour API key immediately before publication.

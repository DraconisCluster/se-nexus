# Contributing to Nexus

Thanks for helping. Nexus is source-available under the [PolyForm Noncommercial License](LICENSE). See the [EULA](EULA.md). You may fork it, but the goal is one strong community version, so please contribute here.

## Please contribute upstream

- **Fixes and features belong in the [original repository](https://github.com/SE-Nexus/NexusGlobal).** Fork, make your change, and open a pull request against `master`.
- Running a fix on your own server first is fine. Please send it here as a pull request so everyone gets it.
- Not sure if a feature fits? Open an issue first so we can discuss it before you spend time on it.
- If you do publish a fork, give it a different name, mark it unofficial, and link back here (see the [EULA](EULA.md)). Please don't re-upload the official releases.

## How to submit

1. Fork the repository and create a branch from `master`.
2. Keep pull requests focused: one fix or feature per PR.
3. Follow the existing code style and naming.
4. Make sure the solution builds in Release. Run `Setup (run before opening solution).bat` first to link your Torch install.
5. Describe what you changed and how you tested it, in game if possible.

Pull requests from forks don't run the CI build automatically, because CI uses a self-hosted runner. A maintainer builds them before merging.

## Licensing of contributions

By submitting a contribution (code, assets, documentation, or anything else), you confirm that:

1. You wrote it, or you have the right to submit it.
2. Your contribution is distributed as part of the project under the project's [LICENSE](LICENSE) and [EULA](EULA.md).
3. You grant the maintainer (Garrett Fulghum (Casimir255)) a perpetual, worldwide, royalty-free, irrevocable license to use, modify, distribute, sublicense, and relicense your contribution, including under commercial terms. This lets the project grant commercial permission or change its license later without tracking down every contributor.
4. You keep the copyright to your contribution.

To confirm this, tick the checkbox in the pull request template and sign off every commit with `git commit -s`. That adds a `Signed-off-by: Your Name <email>` line. Pull requests without both can't be merged.

If you can't agree to this, please open an issue describing the change instead of sending code.

## Reporting bugs and security issues

- Bugs: open an issue with steps to reproduce, the Space Engineers / Torch version, and logs.
- Security problems: see [SECURITY.md](SECURITY.md). Please don't post them publicly.

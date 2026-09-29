# Ability Arcade site documentation

The site at abilityarcade.com: an Astro site deployed as a Cloudflare Worker,
serving the public pages, the Player and Caretaker sign-in pages, and the
signed-in pages that read the Ability Arcade API.

People who use this site have limited mobility, and many use a switch,
keyboard, screen reader, or magnification. **Accessibility is the first
requirement for every change, not a later pass.**

| Document                                             | Read it when                                                                                                                                       |
| ---------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------- |
| [README-Accessibility.md](./README-Accessibility.md) | Before adding or changing any page, component, or color. The rules, how they are checked, and what has gone wrong before.                          |
| [README-StyleGuide.md](./README-StyleGuide.md)       | Before designing anything. Color tokens, type, layout, components, and how the site writes.                                                        |
| [README-Testing.md](./README-Testing.md)             | Before adding a page, a script, or a test. Every check, what it catches, and what none of them catch.                                              |
| [README-Hosting.md](./README-Hosting.md)             | Before changing how the site is built or deployed, or when a deploy goes wrong. Staging and live, the pipeline, the smoke test, and rollback.      |
| [README-API.md](./README-API.md)                     | Before writing code that calls `/v1`. How requests reach the API, how sign-in and sessions work, every endpoint the site uses, and how to add one. |

How the code fits together is in [`../README.md`](../README.md).

## The short version

```sh
npm install
npm run dev              # http://localhost:4321
npm run build            # lint + unit tests + typecheck, then build
npm run test:app         # build, then the browser suite (Playwright + axe)
npm run test:a11y        # build, then pa11y over the public pages
```

`npm run build` fails on a lint error, a failing unit test (including every
color contrast pair), or a type error. The two browser suites need a build and
Chrome, so they run separately; run both before asking for review.

/*
  Ambient declarations. This file must stay free of top-level imports: an
  import would turn it into a module, and the `declare module` below would
  then become an augmentation of a module that doesn't exist.
*/

/*
  Types for the one server-side import the site makes from the Workers runtime.

  worker-configuration.d.ts is generated with `--include-runtime=false`
  (`npm run generate-types`). The full Workers runtime types declare a global
  `Element` for Cloudflare's HTMLRewriter, which replaces the DOM's
  `Element.append` in every browser script on the site. Leaving the runtime out
  keeps the page scripts typed against the real DOM, and this declaration
  gives the /v1 proxy its `env`, typed from the bindings in wrangler.jsonc.
*/
declare module "cloudflare:workers" {
  export const env: Cloudflare.Env;
}

interface Window {
  /**
   * Installed by THEME_INIT_SCRIPT, which runs inline in <head> before the
   * module graph loads. ThemeToggle calls it so the click path and the
   * before-paint path share one implementation.
   */
  __setTheme: (choice: import("./config/theme").ThemeChoice) => void;
}

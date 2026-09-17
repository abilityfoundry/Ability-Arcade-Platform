# Website MVP

`web/` is a static site. Account login talks to the Cloudflare Worker.
The dashboard still reads sample JSON until a later Server Data slice.

| Page | File | Role |
| ---- | ---- | ---- |
| Home | `web/index.html` | Platform: VR headset + 2D in the browser |
| Games | `web/games.html` | Five titles, which shell they ship on |
| Play | `web/play.html` | Embeds `web/game/` (Unity WebGL when present) |
| Account | `web/account.html` | Firebase Web Auth → Worker HttpOnly cookie |
| Dashboard | `web/dashboard.html` | Session table and totals |

Netlify publish directory is `web/`. See [`README-Hosting.md`](./README-Hosting.md).

---

## Dashboard data

`web/js/dashboard.js` fetches `web/data/sessions.json`. The shape is what a
later Worker / D1 query should return:

```json
{
  "generatedAt": "ISO-8601",
  "totals": { "players": 0, "sessions": 0, "minutes": 0 },
  "sessions": [
    {
      "id": "",
      "startedAt": "ISO-8601",
      "platform": "web" | "vr",
      "game": "Monster Mash",
      "minutes": 0,
      "inputMode": "SingleButtonLite",
      "status": "completed"
    }
  ]
}
```

Sample rows are committed so the page is demoable without credentials. Replace
the file, or point `DATA_URL` in `dashboard.js` at an API, when auth is wired.

---

## Accessibility

The site follows the same contrast floor as the org site: body text ≥ 4.5:1,
focus rings visible, targets ≥ 44px, skip link, no information by colour
alone. Brand orange and green are fills, never text on white.

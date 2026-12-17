/*
  Send a request: the headset's AAC board in the browser. Pick a board, open
  boards and pick words, then Send. The request goes to the Player's task
  list (POST /v1/me/tasks), like the headset's Send key, and the Player's
  Caretakers are notified by the app.

  The board data and the request line are in ./aac-board; this file draws
  them and reads words aloud, as the headset does.
*/
import {
  AAC_BOARDS_URL,
  boardCells,
  isObf,
  isPackageList,
  RequestLine,
  taskBody,
  type BoardPackage,
  type Obf,
} from "./aac-board";
import {
  clearReturnFromSignIn,
  fetchMeSummary,
  redirectToSignIn,
} from "./auth";
import { workerUrl } from "./config";
import {
  forgetSignedInRole,
  rememberSignedInRole,
} from "../config/signed-in-role";
import { byId } from "./dom";

// The headset's words for sending (OpenBoardSendButton).
const SEND_LABEL = "Send";
const SENDING_LABEL = "Sending…";
const FAILED_LABEL = "Could not send. Try again";
const FAILED_SPEECH = "Could not send request. Please try again.";

const LOAD_FAILED =
  "The boards couldn't be loaded. Check your internet connection, then reload the page.";

const statusEl = byId("aac-status");
const boardEl = byId("aac");
const lineEl = byId("aac-line");
const backBtn = byId<HTMLButtonElement>("aac-back");
const sendBtn = byId<HTMLButtonElement>("aac-send");
const packagesEl = byId<HTMLUListElement>("aac-packages");
const gridEl = byId("aac-grid");

const line = new RequestLine();
let openPackage: BoardPackage | null = null;
let openPackageButton: HTMLButtonElement | null = null;
/** The boards opened in this package, root first, by path in the package. */
const boardStack: string[] = [];
const boardCache = new Map<string, Promise<Obf>>();

let sending = false;
// One id per request, so a retry after a lost reply is not a second task.
let taskId: string | null = null;
let taskSignature = "";
let failedSentence: string | null = null;

/* --- Speech ---------------------------------------------------------------- */

function speak(text: string): void {
  if (!("speechSynthesis" in window) || !text) return;
  window.speechSynthesis.cancel();
  window.speechSynthesis.speak(new SpeechSynthesisUtterance(text));
}

/* --- Boards ---------------------------------------------------------------- */

function boardUrl(pkg: BoardPackage, path: string): string {
  return `${AAC_BOARDS_URL}${encodeURIComponent(pkg.folder)}/${path
    .split("/")
    .map(encodeURIComponent)
    .join("/")}`;
}

function loadBoard(pkg: BoardPackage, path: string): Promise<Obf> {
  const url = boardUrl(pkg, path);
  let board = boardCache.get(url);
  if (!board) {
    board = fetch(url).then(async (response) => {
      const body: unknown = response.ok ? await response.json() : null;
      if (!isObf(body)) throw new Error(`Bad board at ${url}`);
      return body;
    });
    board.catch(() => boardCache.delete(url));
    boardCache.set(url, board);
  }
  return board;
}

async function showBoard(focusFirst: boolean): Promise<void> {
  if (!openPackage) return;
  const pkg = openPackage;
  const path = boardStack[boardStack.length - 1];
  let board: Obf;
  try {
    board = await loadBoard(pkg, path);
  } catch (error) {
    console.error("AAC board failed to load:", error);
    statusEl.hidden = false;
    statusEl.textContent = LOAD_FAILED;
    return;
  }
  if (pkg !== openPackage || path !== boardStack[boardStack.length - 1]) {
    return; // Something else was opened meanwhile.
  }

  gridEl.style.setProperty("--columns", String(board.grid.columns));
  gridEl.setAttribute("aria-label", board.name ?? pkg.name);
  const cells = boardCells(board).map((cell) => {
    if (!cell) {
      const empty = document.createElement("div");
      empty.setAttribute("aria-hidden", "true");
      return empty;
    }
    const button = document.createElement("button");
    button.type = "button";
    button.className = "aac-cell";
    if (cell.child) button.dataset.opens = "";
    if (cell.image) {
      const img = document.createElement("img");
      img.src = boardUrl(pkg, cell.image);
      img.alt = "";
      img.loading = "lazy";
      img.addEventListener("error", () => img.remove());
      button.appendChild(img);
    }
    const label = document.createElement("span");
    label.textContent = cell.label;
    button.appendChild(label);
    button.addEventListener("click", () => {
      speak(cell.label);
      if (cell.child) {
        line.addBoard(cell.label);
        boardStack.push(cell.child);
        void showBoard(true);
      } else {
        line.addWord(cell.label);
      }
      updateLine();
    });
    return button;
  });
  gridEl.replaceChildren(...cells);
  gridEl.hidden = false;
  if (focusFirst) gridEl.querySelector<HTMLButtonElement>("button")?.focus();
}

function openBoardPackage(pkg: BoardPackage, button: HTMLButtonElement): void {
  speak(pkg.name);
  line.clear();
  line.addBoard(pkg.name);
  openPackage = pkg;
  openPackageButton = button;
  boardStack.length = 0;
  boardStack.push(pkg.root);
  for (const b of packagesEl.querySelectorAll("button")) {
    b.setAttribute("aria-pressed", String(b === button));
  }
  updateLine();
  void showBoard(true);
}

function closeBoardPackage(): void {
  openPackage = null;
  boardStack.length = 0;
  line.clear();
  gridEl.hidden = true;
  gridEl.replaceChildren();
  for (const b of packagesEl.querySelectorAll("button")) {
    b.setAttribute("aria-pressed", "false");
  }
  updateLine();
  openPackageButton?.focus();
}

/* --- Request line, Back and Send -------------------------------------------- */

function updateLine(): void {
  lineEl.textContent = line.display;
  backBtn.hidden = openPackage === null;
  sendBtn.hidden = line.sentence.trim() === "" && !sending;
  // Back to Send once the request changes after a failure.
  if (!sending && failedSentence !== null && line.sentence !== failedSentence) {
    failedSentence = null;
    sendBtn.textContent = SEND_LABEL;
  }
}

backBtn.addEventListener("click", () => {
  if (sending) return;
  // A picked word is taken off the request; the board stays.
  if (line.lastIsWord) {
    line.removeLast();
    updateLine();
    return;
  }
  if (boardStack.length > 1) {
    boardStack.pop();
    line.removeLast();
    updateLine();
    void showBoard(false);
    return;
  }
  closeBoardPackage();
});

sendBtn.addEventListener("click", () => {
  void send();
});

async function send(): Promise<void> {
  const sentence = line.sentence;
  if (sending || !sentence.trim()) return;
  sending = true;
  const signature = `${line.packageName}\n${sentence}`;
  if (taskId === null || taskSignature !== signature) {
    taskId = crypto.randomUUID();
    taskSignature = signature;
  }
  sendBtn.textContent = SENDING_LABEL;
  sendBtn.setAttribute("aria-disabled", "true");

  let ok = false;
  try {
    const response = await fetch(workerUrl("/v1/me/tasks"), {
      method: "POST",
      credentials: "include",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(taskBody(taskId, line)),
    });
    ok = response.ok;
  } catch (error) {
    console.warn("[AAC] Could not send Player task:", error);
  }
  sending = false;
  sendBtn.removeAttribute("aria-disabled");

  if (!ok) {
    failedSentence = sentence;
    sendBtn.textContent = FAILED_LABEL;
    speak(FAILED_SPEECH);
    updateLine();
    return;
  }

  taskId = null;
  sendBtn.textContent = SEND_LABEL;
  // As on the headset: back to the board's first page, first word focused.
  line.keepOnlyPackage();
  if (openPackage) {
    boardStack.length = 1;
  }
  updateLine();
  await showBoard(true);
  const first = gridEl.querySelector<HTMLButtonElement>("button");
  if (first) speak(first.textContent ?? "");
}

/* --- Start ------------------------------------------------------------------ */

async function boot(): Promise<void> {
  let summary;
  try {
    summary = await fetchMeSummary();
  } catch {
    statusEl.textContent = LOAD_FAILED;
    return;
  }
  if (summary.status === 401) {
    forgetSignedInRole("player");
    if (redirectToSignIn("send-request")) {
      statusEl.textContent = "You're not signed in. Taking you to sign in…";
      return;
    }
    statusEl.textContent =
      "You signed in, but this browser isn't keeping you signed in. " +
      "Allow cookies for this site, then sign in again from your account page.";
    return;
  }
  clearReturnFromSignIn();
  rememberSignedInRole("player");
  if (summary.status !== 200) {
    statusEl.textContent = LOAD_FAILED;
    return;
  }

  const response = await fetch(`${AAC_BOARDS_URL}index.json`);
  const packages: unknown = response.ok ? await response.json() : null;
  if (!isPackageList(packages) || packages.length === 0) {
    statusEl.textContent = LOAD_FAILED;
    return;
  }

  packagesEl.replaceChildren(
    ...packages.map((pkg) => {
      const item = document.createElement("li");
      const button = document.createElement("button");
      button.type = "button";
      button.className = "btn btn-ghost";
      button.textContent = pkg.name;
      button.setAttribute("aria-pressed", "false");
      button.addEventListener("click", () => {
        if (!sending) openBoardPackage(pkg, button);
      });
      item.appendChild(button);
      return item;
    }),
  );
  statusEl.textContent = "";
  statusEl.hidden = true;
  boardEl.hidden = false;
  updateLine();
}

boot().catch((error: unknown) => {
  console.error("Send a request failed to load:", error);
  statusEl.hidden = false;
  statusEl.textContent = LOAD_FAILED;
});

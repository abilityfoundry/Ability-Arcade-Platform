/*
  The headset's AAC board, for the Send a request page: the boards the headset
  reads from StreamingAssets/OpenBoardPackages (served at /aac-boards/ by
  src/integrations/aac-boards.ts), and the request being built.

  It follows the headset's OpenBoard scripts (Unity/Assets/_VR/Scripts/
  OpenBoardAAC and AACTextManager): the line at the top lists the board
  package, the boards opened and the words picked; the request is everything
  after the package; Back takes off a picked word, or goes up a board.

  Pure data only, so test/aac-board.test.ts can check it without a page.
*/

export const AAC_BOARDS_URL = "/aac-boards/";

export interface BoardPackage {
  folder: string;
  name: string;
  root: string;
}

interface ObfButton {
  id: string | number;
  label?: string;
  image_id?: string;
  load_board?: { path?: string };
}

interface ObfImage {
  id: string;
  path?: string;
}

export interface Obf {
  name?: string;
  buttons: ObfButton[];
  images?: ObfImage[];
  grid: { rows: number; columns: number; order: (string | number | null)[][] };
}

/** One cell of a board's grid. Null where the board has no button. */
export type BoardCell = {
  label: string;
  /** The board this button opens, relative to its package; null for a word. */
  child: string | null;
  /** The picture, relative to its package. */
  image: string | null;
} | null;

export function isPackageList(value: unknown): value is BoardPackage[] {
  return (
    Array.isArray(value) &&
    value.every(
      (p) =>
        typeof p === "object" &&
        p !== null &&
        typeof (p as BoardPackage).folder === "string" &&
        typeof (p as BoardPackage).name === "string" &&
        typeof (p as BoardPackage).root === "string",
    )
  );
}

export function isObf(value: unknown): value is Obf {
  if (typeof value !== "object" || value === null) return false;
  const board = value as Obf;
  return (
    Array.isArray(board.buttons) &&
    typeof board.grid === "object" &&
    board.grid !== null &&
    Number.isInteger(board.grid.rows) &&
    Number.isInteger(board.grid.columns) &&
    Array.isArray(board.grid.order)
  );
}

/** The board's cells in grid order, row by row, as the headset lays them out. */
export function boardCells(board: Obf): BoardCell[] {
  const cells: BoardCell[] = [];
  for (let r = 0; r < board.grid.rows; r++) {
    for (let c = 0; c < board.grid.columns; c++) {
      const id = board.grid.order[r]?.[c];
      const button =
        id === null || id === undefined
          ? undefined
          : board.buttons.find((b) => String(b.id) === String(id));
      if (!button) {
        cells.push(null);
        continue;
      }
      const image = board.images?.find((i) => i.id === button.image_id);
      cells.push({
        label: button.label ?? "",
        child: button.load_board?.path || null,
        image: image?.path || null,
      });
    }
  }
  return cells;
}

interface Entry {
  text: string;
  /** True for a picked word; false for the package or an opened board. */
  word: boolean;
}

/** The request line, as the headset's AACTextManager keeps it. */
export class RequestLine {
  private entries: Entry[] = [];

  /** The package or a board that was opened. */
  addBoard(label: string): void {
    this.entries.push({ text: label, word: false });
  }

  /** A word picked on a board: it stays until Back or Send. */
  addWord(word: string): void {
    this.entries.push({ text: word, word: true });
  }

  get lastIsWord(): boolean {
    return this.entries.at(-1)?.word ?? false;
  }

  removeLast(): void {
    this.entries.pop();
  }

  /** After a request is sent: back to just the package. */
  keepOnlyPackage(): void {
    this.entries.length = Math.min(this.entries.length, 1);
  }

  clear(): void {
    this.entries.length = 0;
  }

  /** The package the request was built on, sent as its details. */
  get packageName(): string {
    return this.entries[0]?.text ?? "";
  }

  /** The request: everything after the package, as one line. */
  get sentence(): string {
    return this.entries
      .slice(1)
      .map((e) => e.text)
      .join(" ");
  }

  /** What the line at the top of the board shows. */
  get display(): string {
    return this.entries.map((e) => e.text).join(" > ");
  }
}

/**
 * The body of POST /v1/me/tasks, as the headset sends it: the package name
 * isn't one of the server's categories, so it goes as "other" with the
 * package name as its details (FirestoreService.SendTask).
 */
export function taskBody(taskId: string, line: RequestLine) {
  return {
    taskId,
    category: "other",
    text: line.sentence,
    details: line.packageName || null,
  };
}

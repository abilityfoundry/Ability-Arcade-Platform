import { describe, expect, it } from "vitest";
import {
  boardCells,
  isObf,
  isPackageList,
  RequestLine,
  taskBody,
  type Obf,
} from "../src/scripts/aac-board";

const board: Obf = {
  name: "Quick Core 24",
  buttons: [
    { id: 1, label: "I", image_id: "img-i" },
    { id: 2, label: "do", load_board: { path: "board_1_404.obf" } },
    { id: 3, label: "unused" },
  ],
  images: [{ id: "img-i", path: "images/i.png" }],
  grid: {
    rows: 2,
    columns: 2,
    order: [
      [1, null],
      ["2", 99],
    ],
  },
};

describe("boardCells", () => {
  it("lays out the grid order row by row, with gaps where there is no button", () => {
    expect(boardCells(board)).toEqual([
      { label: "I", child: null, image: "images/i.png" },
      null,
      { label: "do", child: "board_1_404.obf", image: null },
      null,
    ]);
  });
});

describe("RequestLine", () => {
  it("follows the headset: the board, opened boards and words; the request is after the board", () => {
    const line = new RequestLine();
    line.addBoard("Quick Core 24");
    line.addBoard("want");
    line.addWord("water");
    line.addWord("please");
    expect(line.display).toBe("Quick Core 24 > want > water > please");
    expect(line.sentence).toBe("want water please");
    expect(line.lastIsWord).toBe(true);

    line.removeLast();
    expect(line.sentence).toBe("want water");

    line.keepOnlyPackage();
    expect(line.display).toBe("Quick Core 24");
    expect(line.sentence).toBe("");
  });

  it("sends as the headset does: category other, the board name as details", () => {
    const line = new RequestLine();
    line.addBoard("Quick Core 40");
    line.addWord("help");
    expect(taskBody("id-1", line)).toEqual({
      taskId: "id-1",
      category: "other",
      text: "help",
      details: "Quick Core 40",
    });
  });
});

describe("validation", () => {
  it("accepts the board index and boards, and refuses anything else", () => {
    expect(isPackageList([{ folder: "a", name: "A", root: "b.obf" }])).toBe(
      true,
    );
    expect(isPackageList([{ folder: "a" }])).toBe(false);
    expect(isObf(board)).toBe(true);
    expect(isObf({ buttons: [] })).toBe(false);
  });
});

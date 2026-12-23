export const accents = [
  { id: "blue", label: "Blue", swatch: "#2759cd" },
  { id: "teal", label: "Teal", swatch: "#08776c" },
  { id: "green", label: "Green", swatch: "#32713b" },
  { id: "purple", label: "Purple", swatch: "#6b42b9" },
  { id: "rose", label: "Rose", swatch: "#aa365c" },
  { id: "amber", label: "Amber", swatch: "#8a570b" },
  { id: "slate", label: "Slate", swatch: "#4f6075" },
] as const;

export type Accent = (typeof accents)[number]["id"];

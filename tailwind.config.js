/** @type {import('tailwindcss').Config} */
module.exports = {
  content: ["./Components/**/*.{razor,html}"],
  theme: {
    extend: {
      colors: {
        obsidian: "#090B10",
        panel: "#11141D",
        surface: "#171B26",
        borderline: "#242A3A",
        muted: "#8B95AE",
        riskLow: "#10B981",
        riskElevated: "#F59E0B",
        riskCritical: "#EF4444",
        accent: "#3B82F6",
      },
      fontFamily: {
        sans: ["Inter", "ui-sans-serif", "system-ui", "sans-serif"],
        mono: ['"JetBrains Mono"', "ui-monospace", "SFMono-Regular", "monospace"],
      },
    },
  },
  plugins: [],
};

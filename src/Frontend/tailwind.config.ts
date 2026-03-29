import type { Config } from "tailwindcss";

export default {
  content: ["./index.html", "./src/**/*.{ts,tsx}"],
  theme: {
    extend: {
      colors: {
        ink: "#0e1726",
        mist: "#edf2f7",
        ember: "#ef6c43",
        ocean: "#0f7b8a",
        canary: "#f6c35b"
      },
      fontFamily: {
        display: ["'Space Grotesk'", "ui-sans-serif", "sans-serif"],
        body: ["'IBM Plex Sans'", "ui-sans-serif", "sans-serif"]
      },
      boxShadow: {
        halo: "0 24px 80px rgba(14, 23, 38, 0.14)"
      },
      backgroundImage: {
        haze:
          "radial-gradient(circle at top left, rgba(246,195,91,0.55), transparent 28%), radial-gradient(circle at top right, rgba(15,123,138,0.25), transparent 30%), linear-gradient(135deg, #fffaf2 0%, #f3f7ff 58%, #eef8f6 100%)"
      }
    }
  },
  plugins: []
} satisfies Config;

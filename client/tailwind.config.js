const token = name => `var(--${name})`;

module.exports = {
  content: ["./src/**/*.{html,ts}"],
  darkMode: 'class',
  theme: {
    extend: {
      // Values live in styles.scss, once for each theme.
      colors: Object.fromEntries(['ground', 'panel', 'ink', 'muted', 'line', 'rail', 'signal', 'accent', 'ok', 'part', 'bad'].map(name => [name, token(name)])),
      fontFamily: {
        sans: ['"Sofia Sans Variable"', 'system-ui', 'sans-serif'],
        display: ['"Sofia Sans Condensed Variable"', '"Sofia Sans Variable"', 'sans-serif'],
        mono: ['"JetBrains Mono Variable"', 'ui-monospace', 'monospace'],
      },
      typography: {
        DEFAULT: {
          css: {
            '--tw-prose-body': token('ink'), '--tw-prose-headings': token('ink'), '--tw-prose-bold': token('ink'),
            '--tw-prose-links': token('accent'), '--tw-prose-code': token('ink'), '--tw-prose-bullets': token('muted'),
            '--tw-prose-counters': token('muted'), '--tw-prose-quotes': token('ink'), '--tw-prose-quote-borders': token('line'),
            '--tw-prose-hr': token('line'), '--tw-prose-th-borders': token('line'), '--tw-prose-td-borders': token('line'),
            'code::before': { content: 'none' }, 'code::after': { content: 'none' },
            ':not(pre) > code': { backgroundColor: token('panel'), borderRadius: '4px', padding: '0.1em 0.35em', fontWeight: '500' },
          },
        },
      },
    },
  },
  plugins: [require("@tailwindcss/typography")],
}

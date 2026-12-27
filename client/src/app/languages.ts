export interface Language {
  /** What the API calls it */
  id: string;
  name: string;
  prism: string;
  /** The first one is used for downloads */
  extensions: string[];
}

export const languages: Language[] = [
  { id: 'C++', name: 'C++', prism: 'cpp', extensions: ['cpp', 'cxx', 'cc'] },
  { id: 'C#', name: 'C#', prism: 'csharp', extensions: ['cs'] },
  { id: 'PYTHON', name: 'Python', prism: 'python', extensions: ['py'] }
];

/** Unknown languages of old solutions are shown as C++. */
export function languageById(id: string): Language {
  return languages.find(language => language.id == id) ?? languages[0];
}

export function languageByFile(name: string): Language | undefined {
  const extension = name.split('.').pop().toLowerCase();
  return languages.find(language => language.extensions.includes(extension));
}

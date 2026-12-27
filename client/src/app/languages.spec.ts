import { languageByFile, languageById } from './languages';

describe('languages', () => {
  it('are recognised by file name', () => {
    expect(languageByFile('Main.CS').id).toBe('C#');
    expect(languageByFile('my.solution.cc').id).toBe('C++');
    expect(languageByFile('notes.txt')).toBeUndefined();
  });

  it('fall back to C++', () => expect(languageById('CPP').prism).toBe('cpp'));
});

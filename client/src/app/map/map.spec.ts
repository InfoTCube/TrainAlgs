import { linesOf } from './map.component';

describe('linesOf', () => {
  const station = (nameTag: string, solved: boolean, ...tags: string[]) => ({ nameTag, name: nameTag, solved, tags });

  it('puts a task on every line of its topics and finds the next stop', () => {
    const lines = linesOf([station('A', true, 'math', 'dp'), station('B', false, 'math'), station('C', false)]);
    expect(lines.map(line => [line.tag, line.stations.length, line.solved, line.next?.nameTag])).toEqual([
      ['math', 2, 1, 'B'], ['dp', 1, 1, undefined], ['other', 1, 0, 'C']
    ]);
  });
});

import { Friends, relationTo } from './friends';

describe('relationTo', () => {
  it('knows friends, both kinds of requests and strangers', () => {
    const friends: Friends = { friends: [{ username: 'ann', lastActive: '', rating: null, solved: 0 }], incoming: ['bob'], sent: ['eve'], duels: [] };
    expect(['ann', 'bob', 'eve', 'zoe'].map(name => relationTo(name, friends))).toEqual(['friend', 'incoming', 'sent', 'none']);
  });
});

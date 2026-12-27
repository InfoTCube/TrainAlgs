import { messagesOf } from '../interceptors/error.interceptor';
import { rolesFromToken } from './account.service';

describe('rolesFromToken', () => {
  const token = (payload: object) => 'x.' + btoa(JSON.stringify(payload)).replace(/\+/g, '-').replace(/\//g, '_').replace(/=/g, '') + '.x';

  it('reads one role, several and none', () => {
    expect(rolesFromToken(token({ role: 'Member' }))).toEqual(['Member']);
    expect(rolesFromToken(token({ role: ['Member', 'Admin'] }))).toEqual(['Member', 'Admin']);
    expect(rolesFromToken(token({}))).toEqual([]);
  });

  it('reads base64url', () => {
    const tricky = token({ name: '???>>>~~~', role: 'Member' });
    expect(tricky).toMatch(/[-_]/);
    expect(rolesFromToken(tricky)).toEqual(['Member']);
  });
});

describe('messagesOf', () => {
  it('knows every shape the API answers with', () => {
    expect(messagesOf('Username is taken')).toEqual(['Username is taken']);
    expect(messagesOf([{ code: 'x', description: 'Too short' }])).toEqual(['Too short']);
    expect(messagesOf({ errors: { Name: ['a', 'b'], Code: ['c'] } })).toEqual(['a', 'b', 'c']);
    expect(messagesOf(null)).toEqual(['Errors.TryAgain']);
  });
});

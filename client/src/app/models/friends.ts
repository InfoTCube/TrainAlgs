export interface Friend {
  username: string;
  lastActive: string;
  /** Null before the first competition */
  rating: number | null;
  solved: number;
}

export interface Friends {
  friends: Friend[];
  /** Who waits for my answer */
  incoming: string[];
  /** Who hasn't answered me yet */
  sent: string[];
  /** Duels that friends invite me to */
  duels: { code: string, username: string, minutes: number }[];
}

export type Relation = 'friend' | 'incoming' | 'sent' | 'none';

export function relationTo(username: string, friends: Friends): Relation {
  if(friends.friends.some(friend => friend.username == username)) return 'friend';
  if(friends.incoming.includes(username)) return 'incoming';
  return friends.sent.includes(username) ? 'sent' : 'none';
}

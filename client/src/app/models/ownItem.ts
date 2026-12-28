/** A task or a competition of the signed-in user. */
export interface OwnItem {
  /** Name tag of a task, id of a competition */
  id: string;
  name: string;
  verified: boolean;
  /** Set when a moderator sent it back */
  reviewComment: string | null;
}

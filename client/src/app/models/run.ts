/** Result of running a program on the user's own data */
export interface RunResult {
  runId: string;
  status: string;
  output: string | null;
  time: number;
  memory: number;
}

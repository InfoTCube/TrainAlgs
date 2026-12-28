import { TestGroup } from "./testGroup";

export interface AlgTask {
    name: string;
    nameTag: string;
    content: string;
    tags: string[];
    timeLimit: number;
    memoryLimit: number;
    authorUsername: string;
    /** The running competition the task belongs to */
    competitionId: number | null;
    competitionName: string | null;
    submissionsLeft: number | null;
    exampleTestGroup: TestGroup;
}

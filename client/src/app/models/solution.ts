import { TestGroupSolution } from "./testGroupSolution";

export interface Solution {
    id: number;
    algTaskTag: string;
    algTaskName: string;
    authorUsername: string;
    code: string;
    language: string;
    status: string;
    /** Null until the competition ends */
    points: number | null;
    resultsDate: string | null;
    errorMessage: string;
    date: Date;
    memoryLimit: number;
    testGroups: TestGroupSolution[];
}

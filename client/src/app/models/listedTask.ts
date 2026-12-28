export interface ListedTask {
    name: string;
    nameTag: string;
    tags: string[];
    authorUsername: string;
    memoryLimit: number;
    timeLimit: number;
    submissions: number;
    averageResult: number;
    correctPercent: number;
    rating: number;
    userScore: number;
}

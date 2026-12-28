import { Component, OnInit } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { AlgTask } from 'src/app/models/task';
import { ModeratorService } from 'src/app/services/moderator.service';

@Component({
    selector: 'app-verify-task-detail',
    templateUrl: './verify-task-detail.component.html',
    standalone: false
})
export class VerifyTaskDetailComponent implements OnInit {
  task: AlgTask;

  constructor(private readonly moderatorService: ModeratorService, private readonly route: ActivatedRoute) { }

  ngOnInit(): void {
    this.moderatorService.getTaskToVerify(this.route.snapshot.paramMap.get('nameTag')).subscribe(task => this.task = task);
  }
}

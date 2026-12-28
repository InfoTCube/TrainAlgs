import { Component, OnInit } from '@angular/core';
import { ListedTask } from 'src/app/models/listedTask';
import { ListingParams } from 'src/app/models/listingParams';
import { Pagination } from 'src/app/models/pagination';
import { ModeratorService } from 'src/app/services/moderator.service';

@Component({
    selector: 'app-verify-tasks',
    templateUrl: './verify-tasks.component.html',
    standalone: false
})
export class VerifyTasksComponent implements OnInit {
  tasks: ListedTask[];
  pagination: Pagination;
  params = new ListingParams();
  selected: ListedTask;

  constructor(private readonly moderatorService: ModeratorService) { }

  ngOnInit(): void {
    this.load();
  }

  load() {
    this.moderatorService.getTasksToVerify(this.params).subscribe(response => {
      this.tasks = response.result;
      this.pagination = response.pagination;
    });
  }

  pageChanged(page: number) {
    this.params.pageNumber = page;
    this.load();
  }

  verifyTask() {
    this.moderatorService.verify('tasks', this.selected.nameTag).subscribe(() => this.load());
  }
}

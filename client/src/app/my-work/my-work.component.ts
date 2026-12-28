import { Component, inject } from '@angular/core';
import { CompetitionsService } from '../services/competitions.service';
import { TasksService } from '../services/tasks.service';

/** Tasks and competitions the user has written, with what the moderators said about them. */
@Component({
    selector: 'app-my-work',
    templateUrl: './my-work.component.html',
    standalone: false
})
export class MyWorkComponent {
  lists = [
    { title: 'Menu.Tasks', url: '/tasks', tab: ['statement'], add: '/tasks/add-task', addLabel: 'Tasks.Tasks.AddYourOwnTask', items$: inject(TasksService).getOwnTasks() },
    { title: 'Menu.Competitions', url: '/competitions', tab: [], add: '/competitions/add', addLabel: 'Competitions.Adding.Title', items$: inject(CompetitionsService).getOwnCompetitions() }
  ];
}

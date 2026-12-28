import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { ConfirmEmailComponent } from './account/confirm-email.component';
import { ForgotPasswordComponent } from './account/forgot-password.component';
import { ResetPasswordComponent } from './account/reset-password.component';
import { MyWorkComponent } from './my-work/my-work.component';
import { DuelComponent } from './duels/duel.component';
import { DuelsComponent } from './duels/duels.component';
import { FriendsComponent } from './friends/friends.component';
import { LeaderboardComponent } from './leaderboard/leaderboard.component';
import { MapComponent } from './map/map.component';
import { UsersComponent } from './admin/users/users.component';
import { NotFoundComponent } from './errors/not-found/not-found.component';
import { ServerErrorComponent } from './errors/server-error/server-error.component';
import { guest, hasRole, signedIn, taskTab } from './guards/guards';
import { CompetitionAddingComponent } from './competitions/competition-adding/competition-adding.component';
import { CompetitionDetailComponent } from './competitions/competition-detail/competition-detail.component';
import { VerifyCompetitionsComponent } from './moderator/verify-competitions/verify-competitions.component';
import { VerifyCompetitionDetailComponent } from './moderator/verify-competition-detail/verify-competition-detail.component';
import { HomeComponent } from './home/home.component';
import { MemberDetailComponent } from './members/member-detail/member-detail.component';
import { VerifyTaskDetailComponent } from './moderator/verify-task-detail/verify-task-detail.component';
import { VerifyTasksComponent } from './moderator/verify-tasks/verify-tasks.component';
import { SignInComponent } from './sign-in/sign-in.component';
import { SignUpComponent } from './sign-up/sign-up.component';
import { SolutionDetailComponent } from './solutions/solution-detail/solution-detail.component';
import { SolutionsComponent } from './solutions/solutions/solutions.component';
import { TaskAddingComponent } from './tasks/task-adding/task-adding.component';
import { TaskDetailComponent } from './tasks/task-detail/task-detail.component';
import { TasksComponent } from './tasks/tasks/tasks.component';
import { CompetitionsComponent } from './competitions/competitions/competitions.component';

const routes: Routes = [
  {path: '', component: HomeComponent},
  {path: 'tasks', component: TasksComponent},
  {path: 'competitions', component: CompetitionsComponent},
  {path: 'tasks/:nameTag/edit', component: TaskAddingComponent, canActivate: [signedIn]},
  {path: 'tasks/:nameTag/:tab', component: TaskDetailComponent, canActivate: [taskTab]},
  {path: 'competitions/add', component: CompetitionAddingComponent, canActivate: [signedIn]},
  {path: 'competitions/:id/edit', component: CompetitionAddingComponent, canActivate: [signedIn]},
  {path: 'competitions/:id', component: CompetitionDetailComponent},
  {path: 'forgot_password', component: ForgotPasswordComponent},
  {path: 'reset_password', component: ResetPasswordComponent},
  {path: 'confirm_email', component: ConfirmEmailComponent},
  {path: 'leaderboard', component: LeaderboardComponent},
  {path: 'map', component: MapComponent},
  {path: 'not-found', component: NotFoundComponent},
  {path: 'server-error', component: ServerErrorComponent},
  {path: 'members/:username', component: MemberDetailComponent},
  {
    path: '',
    runGuardsAndResolvers: 'always',
    canActivate: [signedIn],
    children: [
      {path: 'duels', component: DuelsComponent},
      {path: 'duels/:code', component: DuelComponent},
      {path: 'friends', component: FriendsComponent},
      {path: 'my-work', component: MyWorkComponent},
      {path: 'solutions', component: SolutionsComponent},
      {path: 'solutions/:id', component: SolutionDetailComponent},
      {path: 'tasks/add-task', component: TaskAddingComponent},
      {path: 'moderator/verify-tasks', component: VerifyTasksComponent, canActivate: [hasRole('Admin', 'Moderator')]},
      {path: 'moderator/verify-tasks/:nameTag', component: VerifyTaskDetailComponent, canActivate: [hasRole('Admin', 'Moderator')]},
      {path: 'moderator/verify-competitions', component: VerifyCompetitionsComponent, canActivate: [hasRole('Admin', 'Moderator')]},
      {path: 'moderator/verify-competitions/:id', component: VerifyCompetitionDetailComponent, canActivate: [hasRole('Admin', 'Moderator')]},
      {path: 'admin/users', component: UsersComponent, canActivate: [hasRole('Admin')]}
    ]
  },
  {
    path: '',
    runGuardsAndResolvers: 'always',
    canActivate: [guest],
    children: [
      {path: 'sign_up', component: SignUpComponent},
      {path: 'sign_in', component: SignInComponent},
    ]
  },
  {path: '**', component: NotFoundComponent, pathMatch: 'full'}
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule]
})
export class AppRoutingModule { }

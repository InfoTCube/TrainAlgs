import { NgModule } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { AppRoutingModule } from './app-routing.module';
import { AppComponent } from './app.component';
import { NavComponent } from './nav/nav.component';
import { SignInComponent } from './sign-in/sign-in.component';
import { SignUpComponent } from './sign-up/sign-up.component';
import { HomeComponent } from './home/home.component';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { HttpClient, HTTP_INTERCEPTORS, provideHttpClient, withInterceptorsFromDi } from '@angular/common/http'
import { ErrorInterceptor } from './interceptors/error.interceptor';
import { NotFoundComponent } from './errors/not-found/not-found.component';
import { ServerErrorComponent } from './errors/server-error/server-error.component';
import { JwtInterceptor } from './interceptors/jwt.interceptor';
import { MemberDetailComponent } from './members/member-detail/member-detail.component';
import { BrowserAnimationsModule } from "@angular/platform-browser/animations";
import { LoadingInterceptor } from './interceptors/loading.interceptor';
import { TasksComponent } from './tasks/tasks/tasks.component';
import { TaskDetailComponent } from './tasks/task-detail/task-detail.component';
import { MarkdownModule } from 'ngx-markdown';
import { FooterComponent } from './footer/footer.component';
import { SolutionsComponent } from './solutions/solutions/solutions.component';
import { SolutionDetailComponent } from './solutions/solution-detail/solution-detail.component';
import { NgxPaginationModule } from 'ngx-pagination';
import { PagerComponent } from './modules/pager/pager.component';
import { StatementComponent } from './modules/statement/statement.component';
import { TestLineComponent } from './modules/test-line/test-line.component';
import { CodeViewerComponent } from './modules/code-viewer/code-viewer.component';
import { SharedModule } from './modules/shared.module';
import { CodeEditorComponent } from './modules/code-editor/code-editor.component';
import { TimeagoModule } from 'ngx-timeago';
import { HasRoleDirective } from './directives/has-role.directive';
import { VerifyTasksComponent } from './moderator/verify-tasks/verify-tasks.component';
import { VerifyTaskDetailComponent } from './moderator/verify-task-detail/verify-task-detail.component';
import { TaskAddingComponent } from './tasks/task-adding/task-adding.component';
import { NgxChartsModule } from '@swimlane/ngx-charts';
import { TranslateLoader, TranslateModule } from '@ngx-translate/core';
import { TranslateHttpLoader } from '@ngx-translate/http-loader';
import { CompetitionAddingComponent } from './competitions/competition-adding/competition-adding.component';
import { CompetitionDetailComponent } from './competitions/competition-detail/competition-detail.component';
import { ModeratorTabsComponent } from './moderator/moderator-tabs.component';
import { VerifyCompetitionsComponent } from './moderator/verify-competitions/verify-competitions.component';
import { VerifyCompetitionDetailComponent } from './moderator/verify-competition-detail/verify-competition-detail.component';
import { TaskFormComponent } from './modules/task-form/task-form.component';
import { ConfirmEmailComponent } from './account/confirm-email.component';
import { ForgotPasswordComponent } from './account/forgot-password.component';
import { ResetPasswordComponent } from './account/reset-password.component';
import { MyWorkComponent } from './my-work/my-work.component';
import { EmailReminderComponent } from './account/email-reminder.component';
import { ReviewComponent } from './moderator/review/review.component';
import { DuelComponent } from './duels/duel.component';
import { DuelsComponent } from './duels/duels.component';
import { FriendButtonComponent } from './friends/friend-button.component';
import { FriendsComponent } from './friends/friends.component';
import { LeaderboardComponent } from './leaderboard/leaderboard.component';
import { MapComponent } from './map/map.component';
import { RatingComponent } from './members/rating/rating.component';
import { DailyTaskComponent } from './tasks/daily-task/daily-task.component';
import { UsersComponent } from './admin/users/users.component';
import { CompetitionsComponent } from './competitions/competitions/competitions.component';

@NgModule({ declarations: [
        AppComponent,
        NavComponent,
        SignInComponent,
        SignUpComponent,
        HomeComponent,
        NotFoundComponent,
        ServerErrorComponent,
        MemberDetailComponent,
        TasksComponent,
        TaskDetailComponent,
        FooterComponent,
        SolutionsComponent,
        SolutionDetailComponent,
        PagerComponent,
        StatementComponent,
        TestLineComponent,
        CodeViewerComponent,
        CodeEditorComponent,
        HasRoleDirective,
        VerifyTasksComponent,
        VerifyTaskDetailComponent,
        TaskAddingComponent,
        CompetitionsComponent,
        DailyTaskComponent,
        DuelComponent,
        DuelsComponent,
        FriendButtonComponent,
        FriendsComponent,
        LeaderboardComponent,
        MapComponent,
        RatingComponent,
        ConfirmEmailComponent,
        EmailReminderComponent,
        ForgotPasswordComponent,
        ResetPasswordComponent,
        MyWorkComponent,
        ReviewComponent,
        CompetitionAddingComponent,
        CompetitionDetailComponent,
        ModeratorTabsComponent,
        VerifyCompetitionsComponent,
        VerifyCompetitionDetailComponent,
        TaskFormComponent,
        UsersComponent
    ],
    bootstrap: [AppComponent], imports: [BrowserModule,
        AppRoutingModule,
        FormsModule,
        ReactiveFormsModule,
        NgxPaginationModule,
        BrowserAnimationsModule,
        SharedModule,
        NgxChartsModule,
        MarkdownModule.forRoot(),
        TimeagoModule.forRoot(),
        TranslateModule.forRoot({
            loader: {
                provide: TranslateLoader,
                useFactory: HttpLoaderFactory,
                deps: [HttpClient]
            },
            defaultLanguage: 'en'
        })], providers: [
        { provide: HTTP_INTERCEPTORS, useClass: ErrorInterceptor, multi: true },
        { provide: HTTP_INTERCEPTORS, useClass: JwtInterceptor, multi: true },
        { provide: HTTP_INTERCEPTORS, useClass: LoadingInterceptor, multi: true },
        provideHttpClient(withInterceptorsFromDi())
    ] })
export class AppModule {}

export function HttpLoaderFactory(http: HttpClient): TranslateHttpLoader {
  return new TranslateHttpLoader(http);
}

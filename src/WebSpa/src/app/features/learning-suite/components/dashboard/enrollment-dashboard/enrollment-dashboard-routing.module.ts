import { Routes } from "@angular/router";
import { EnrollmentProfileComponent } from "./components/enrollment-profile/enrollment-profile.component";
import { EnrollmentDashboardComponent } from "./enrollment-dashboard.component";
import { TaLabScheduleComponent } from "./components/ta-lab-schedule/ta-lab-schedule.component";
import { SubmitHelpRequestComponent } from "./components/submit-help-request/submit-help-request.component";
import { HelpRequestListComponent } from "./components/help-request-list/help-request-list.component";
import { CurrentUserHelpRequestListComponent } from "./components/current-user-help-request-list/current-user-help-request-list.component";
import { HelpRequestDashboardComponent } from "./components/help-request-dashboard/help-request-dashboard.component";
import { ManageFoldersComponent } from "./components/piazza/manage-folders/manage-folders.component";
import { PostsListComponent } from "./components/piazza/posts-list/posts-list.component";
import { QuestionListByWeekDayComponent } from "./components/assessment-hub/question-list-by-week-day/question-list-by-week-day.component";
import { QuestionPlayerComponent } from "../../questions/question-player/question-player.component";


export const enrollmentRoutes: Routes = [


  {
    path: '',
    redirectTo: 'enrollment-profile',
    pathMatch: 'full'
  },
  {
    path: 'enrollment-profile',
    component: EnrollmentProfileComponent
  },
  {
    path: 'ta-lab-schedule',
    component: TaLabScheduleComponent
  },
  {
    path: 'submit-help-request',
    component: SubmitHelpRequestComponent
  },
  {
    path: 'help-request-list',
    component: HelpRequestListComponent
  },
  {
    path: 'my-help-request-list',
    component: CurrentUserHelpRequestListComponent
  },
  {
    path: 'help-request-dashboard',
    component: HelpRequestDashboardComponent
  },
  {
    path: 'manage-folders',
    component: ManageFoldersComponent
  },
  {
    path: 'post-list',
    component: PostsListComponent
  },
  {
    path: 'questions-by-course',
    component: QuestionListByWeekDayComponent,
  },
  {
    path: 'questions-detail/:questionId',
    component: QuestionPlayerComponent
  },
  
];
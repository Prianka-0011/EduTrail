
import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';

import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatIconModule } from '@angular/material/icon';

import { QuestionCatalogService } from '../services/question-catalog.service';
import { IQuestionCatalogItem, IQuestionCatalogParent } from '../interfaces/IQuestionCatalogItem';

import { CommonService } from '../../../../../shared/services/common.service';
import { CustomCategory } from '../../../../../shared/interface/customCategory';

import { SideDrawerComponent } from '../../../../../shared/components/side-drawer/side-drawer.component';
import { QuestionCreateOrUpdateComponent } from '../question-create-or-update/question-create-or-update.component';

type QuestionSortColumn = 'title' | 'topic';

@Component({
  selector: 'app-question-list',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatIconModule,
    SideDrawerComponent,
    QuestionCreateOrUpdateComponent
  ],
  templateUrl: './question-list.component.html',
  styleUrls: ['./question-list.component.scss']
})
export class QuestionListComponent implements OnInit {

  questions: IQuestionCatalogItem[] = [];
  filteredQuestions: IQuestionCatalogItem[] = [];
  paged: IQuestionCatalogItem[] = [];

  loading = true;
  error = '';

  isInstructor = false;

  searchText = '';

  drawerOpen = false;
  selectedQuestionId: string | null = null;

  sortColumn: QuestionSortColumn = 'title';
  sortDirection: 'asc' | 'desc' = 'asc';

  pageSizeOptions = [5, 10, 25, 50];
  pageSize = 10;
  currentPage = 1;
  courseOfferingName = "";
  constructor(
    private catalogService: QuestionCatalogService,
    private commonService: CommonService,
    private router: Router,
    private route: ActivatedRoute
  ) {}

  ngOnInit(): void {
    this.loadCurrentUser();
    this.loadQuestions();
  }

  // USER

  private loadCurrentUser(): void {
    this.commonService.getCurrentLoginUser().subscribe({
      next: user => {
        this.isInstructor =
          user.roles?.some(
            role => role.id === CustomCategory.RoleType.Instructor
          ) ?? false;
      },
      error: () => {
        this.isInstructor = false;
      }
    });
  }

  // LOAD QUESTIONS

  private loadQuestions(): void {
    this.loading = true;
    this.error = '';
    const courseOfferingId = this.route.snapshot.paramMap.get('courseOfferingId');

    if (!courseOfferingId) {
          this.error = 'Course offering ID is required.';
          this.loading = false;
          return;
        }
    this.catalogService.getCatalog(courseOfferingId).subscribe({
        next: (item: IQuestionCatalogParent) => {
          this.questions = item?.detailList ?? [];
          this.applyFilter();
          this.loading = false;
          this.courseOfferingName = item.courseOfferingName
        },
      error: err => {
        console.error(err);

        this.error =
          'Failed to load questions. Make sure the backend is running.';

        this.loading = false;
      }
    });
  }

  // DRAWER

  openCreateDrawer(): void {
    if (!this.isInstructor) {
      return;
    }

    this.selectedQuestionId = null;
    this.drawerOpen = true;
  }

  openEditDrawer(
    question: IQuestionCatalogItem,
    event: MouseEvent
  ): void {
    event.stopPropagation();

    if (!this.isInstructor) {
      return;
    }

    this.selectedQuestionId = question.slug;
    this.drawerOpen = true;
  }

  closeDrawer(): void {
    this.drawerOpen = false;
    this.selectedQuestionId = null;
  }

  onQuestionSaved(): void {
    this.closeDrawer();
    this.loadQuestions();
  }

  // SEARCH

  applyFilter(): void {
    const search = this.searchText.trim().toLowerCase();

    this.filteredQuestions = this.questions.filter(question => {
      return (
        question.title?.toLowerCase().includes(search) ||
        question.topic?.toLowerCase().includes(search) ||
        question.slug?.toLowerCase().includes(search) ||
        question.tags?.some(tag =>
          tag.toLowerCase().includes(search)
        ) ||
        question.week?.toString().includes(search) ||
        question.day?.toString().includes(search)
      );
    });

    this.currentPage = 1;
    this.applySortAndPagination();
  }

  // SORT

  applySort(column: QuestionSortColumn): void {
    if (this.sortColumn === column) {
      this.sortDirection =
        this.sortDirection === 'asc' ? 'desc' : 'asc';
    } else {
      this.sortColumn = column;
      this.sortDirection = 'asc';
    }

    this.applySortAndPagination();
  }

  private applySortAndPagination(): void {
    this.filteredQuestions.sort((a, b) => {
      const valueA = (
        this.sortColumn === 'title' ? a.title : a.topic
      ) ?? '';

      const valueB = (
        this.sortColumn === 'title' ? b.title : b.topic
      ) ?? '';

      const result = valueA.localeCompare(
        valueB,
        undefined,
        { sensitivity: 'base' }
      );

      return this.sortDirection === 'asc'
        ? result
        : -result;
    });

    this.updatePagedData();
  }

  // PAGINATION

  private updatePagedData(): void {
    const startIndex = (this.currentPage - 1) * this.pageSize;

    this.paged = this.filteredQuestions.slice(
      startIndex,
      startIndex + this.pageSize
    );
  }

  changePageSize(size: string): void {
    this.pageSize = Number(size);
    this.currentPage = 1;
    this.updatePagedData();
  }

  goToPage(page: number): void {
    if (page < 1 || page > this.totalPages) {
      return;
    }

    this.currentPage = page;
    this.updatePagedData();
  }

  get totalPages(): number {
    return Math.max(
      1,
      Math.ceil(this.filteredQuestions.length / this.pageSize)
    );
  }

  get rangeLabel(): string {
    if (this.filteredQuestions.length === 0) {
      return '0 of 0';
    }

    const start = (this.currentPage - 1) * this.pageSize + 1;

    const end = Math.min(
      this.currentPage * this.pageSize,
      this.filteredQuestions.length
    );

    return `${start}-${end} of ${this.filteredQuestions.length}`;
  }

  // OPEN QUESTION

  open(question: IQuestionCatalogItem): void {
    this.router.navigate([question.slug], {
      relativeTo: this.route
    });
  }

  // DELETE QUESTION

  deleteQuestion(
    question: IQuestionCatalogItem,
    event: MouseEvent
  ): void {
    event.stopPropagation();

    if (!this.isInstructor) {
      return;
    }

    const confirmed = confirm(
      `Delete "${question.title}"? This permanently removes the question and cannot be undone.`
    );

    if (!confirmed) {
      return;
    }

    this.catalogService.deleteQuestion(question.slug).subscribe({
      next: () => {
        this.questions = this.questions.filter(
          q => q.slug !== question.slug
        );

        this.applyFilter();
      },
      error: err => {
        console.error(err);

        alert(
          err?.status === 403
            ? 'You do not have permission to delete questions.'
            : 'Failed to delete question.'
        );
      }
    });
  }
}

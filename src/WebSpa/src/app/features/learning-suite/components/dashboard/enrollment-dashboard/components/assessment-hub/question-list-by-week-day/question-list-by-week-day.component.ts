import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { IQuestionCatalogItem, IQuestionCatalogParent } from '../../../../../questions/interfaces/IQuestionCatalogItem';
import { CommonService } from '../../../../../../../../shared/services/common.service';
import { QuestionCatalogService } from '../../../../../questions/services/question-catalog.service';
import { CustomCategory } from '../../../../../../../../shared/interface/customCategory';
import { QuestionDetailComponent } from '../question-detail/question-detail.component';
import { SideDrawerComponent } from '../../../../../../../../shared/components/side-drawer/side-drawer.component';

interface DayGroup {
  day: number | null;
  label: string;
  questions: IQuestionCatalogItem[];
  open: boolean;
}

interface WeekGroup {
  week: number | null;
  label: string;
  days: DayGroup[];
  open: boolean;
}

@Component({
  selector: 'app-question-list-by-week-day',
  imports: [CommonModule, FormsModule, QuestionDetailComponent, SideDrawerComponent],
  templateUrl: './question-list-by-week-day.component.html',
  styleUrl: './question-list-by-week-day.component.scss'
})
export class QuestionListByWeekDayComponent implements OnInit {
  weeks: WeekGroup[] = [];
  loading = true;
  error = '';
  isInstructor = false;

  savingSlug: string | null = null;
  savedSlug: string | null = null;
  rowError: Record<string, string> = {};
  private expandedWeeks = new Set<string>();
  private expandedDays = new Set<string>();
  private firstLoad = true;
  EMPTY_ID = '00000000-0000-0000-0000-000000000000';
  private items: IQuestionCatalogItem[] = [];
  courseOfferingId = '';
  constructor(
    private catalog: QuestionCatalogService,
    private commonService: CommonService,
    private router: Router,
    private route: ActivatedRoute
  ) {}

  ngOnInit(): void {
    this.commonService.getCurrentLoginUser().subscribe({
      next: user => {
        this.isInstructor = user.roles?.some(r => r.id === CustomCategory.RoleType.Instructor) ?? false;
      },
      error: () => { this.isInstructor = false; }
    });

    this.load();
  }


  private load(): void {
   this.courseOfferingId = this.route.parent?.snapshot.paramMap.get('courseOfferingId') ?? this.EMPTY_ID;
    
   console.log("courseOfferingId", this.courseOfferingId)
      if (!this.courseOfferingId) {
        this.error = 'Course offering ID is required.';
        this.loading = false;
        return;
      }

    this.catalog.getCatalog(this.courseOfferingId).subscribe({
    
      next: (item: IQuestionCatalogParent) => {
          this.items = item?.detailList ?? [];
          this.weeks = this.group(item?.detailList);
          this.loading = false;
      },
      error: err => {
        console.error(err);
        this.error = 'Failed to load questions. Make sure the backend is running.';
        this.loading = false;
      }
    });
  }

  private weekKey(week: number | null): string {
    return week === null ? 'null' : String(week);
  }

  private dayKey(week: number | null, day: number | null): string {
    return `${this.weekKey(week)}:${day === null ? 'null' : day}`;
  }

  // Build a Week -> Day -> Questions tree. Questions with no week/day fall into
  // an "Unassigned" week / "Unscheduled" day, always sorted last.
  private group(items: IQuestionCatalogItem[]): WeekGroup[] {
    const weekMap = new Map<number | null, Map<number | null, IQuestionCatalogItem[]>>();

    for (const q of items) {
      const w = q.week ?? null;
      const d = q.day ?? null;
      if (!weekMap.has(w)) weekMap.set(w, new Map());
      const dayMap = weekMap.get(w)!;
      if (!dayMap.has(d)) dayMap.set(d, []);
      dayMap.get(d)!.push(q);
    }

    // null (unassigned) sorts after any real number.
    const key = (v: number | null) => (v === null ? Number.POSITIVE_INFINITY : v);
    const sortedWeeks = [...weekMap.keys()].sort((a, b) => key(a) - key(b));

    // On the very first render, expand the first week and its days by default.
    if (this.firstLoad && sortedWeeks.length > 0) {
      const first = sortedWeeks[0];
      this.expandedWeeks.add(this.weekKey(first));
      for (const d of weekMap.get(first)!.keys()) {
        this.expandedDays.add(this.dayKey(first, d));
      }
      this.firstLoad = false;
    }

    return sortedWeeks.map(w => {
      const dayMap = weekMap.get(w)!;
      const sortedDays = [...dayMap.keys()].sort((a, b) => key(a) - key(b));

      const days: DayGroup[] = sortedDays.map(d => ({
        day: d,
        label: d === null ? 'Unscheduled' : `Day ${d}`,
        questions: dayMap.get(d)!.slice().sort((x, y) => x.title.localeCompare(y.title)),
        open: this.expandedDays.has(this.dayKey(w, d))
      }));

      return {
        week: w,
        label: w === null ? 'Unassigned' : `Week ${w}`,
        days,
        open: this.expandedWeeks.has(this.weekKey(w))
      };
    });
  }

  toggleWeek(w: WeekGroup): void {
    w.open = !w.open;
    const k = this.weekKey(w.week);
    if (w.open) this.expandedWeeks.add(k); else this.expandedWeeks.delete(k);
  }

  toggleDay(w: WeekGroup, d: DayGroup): void {
    d.open = !d.open;
    const k = this.dayKey(w.week, d.day);
    if (d.open) this.expandedDays.add(k); else this.expandedDays.delete(k);
  }

  // openQuestionDetail(q: IQuestionCatalogItem): void {
  //   console.log(q.slug+"Hello Q")
  //   this.router.navigate(['/learning-suite/questions', q.slug], {
  //     queryParams: { from: 'participants' }
  //   });
  // }

  questionDrawerOpen = false;

selectedQuestion: IQuestionCatalogItem | null = null;

openQuestionDetail(question: IQuestionCatalogItem): void {
  this.selectedQuestion = question;
  this.questionDrawerOpen = true;
   let questionId = question.questionId
    this.router.navigate([], {

      queryParams: {
        questionId
      },

      queryParamsHandling: 'merge'

    });
}

closeQuestionDrawer(): void {
  this.questionDrawerOpen = false;
  this.selectedQuestion = null;
   this.router.navigate([], {

      queryParams: {
        id: undefined
      },

      queryParamsHandling: 'merge'

    });
}

  totalQuestions(w: WeekGroup): number {
    return w.days.reduce((n, d) => n + d.questions.length, 0);
  }

  // Normalise an input value (empty string / 0 / negative) to a valid week/day or null.
  private clean(v: number | null | undefined): number | null {
    if (v === null || v === undefined || (v as unknown as string) === '') return null;
    const n = Number(v);
    return Number.isFinite(n) && n >= 1 ? Math.floor(n) : null;
  }

  // Save a question's week/day assignment (instructor only).
  save(q: IQuestionCatalogItem): void {
    const week = this.clean(q.week);
    const day = this.clean(q.day);
    this.savingSlug = q.slug;
    this.savedSlug = null;
    delete this.rowError[q.slug];
    console.log(q.questionId+"this question")
    this.catalog.setSchedule(q.questionId, q.courseOfferingId, week, day).subscribe({
      next: () => {
        this.savingSlug = null;
        this.savedSlug = q.slug;
        q.week = week;
        q.day = day;
        const stored = this.items.find(i => i.slug === q.slug);
        if (stored) { stored.week = week; stored.day = day; }
        this.weeks = this.group(this.items);
        setTimeout(() => { if (this.savedSlug === q.slug) this.savedSlug = null; }, 2000);
      },
      error: err => {
        this.savingSlug = null;
        this.rowError[q.slug] = err?.status === 403
          ? 'Instructors only.'
          : err?.status === 400
            ? 'Week/Day must be 1 or more.'
            : 'Save failed.';
      }
    });
  }
}

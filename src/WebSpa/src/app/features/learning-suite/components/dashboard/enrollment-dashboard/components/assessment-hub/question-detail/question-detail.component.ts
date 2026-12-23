import {
  Component,
  OnInit,
  ViewChild,
  inject,
  Input,
  Output,
  EventEmitter
} from '@angular/core';

import { CommonModule } from '@angular/common';

import { DynamicQuestionRendererDirective } from '../../../../../questions/player/dynamic-question-renderer.directive';
import { QuestionCatalogService } from '../../../../../questions/services/question-catalog.service';
import { SubmissionResult } from '../../../../../questions/interfaces/IPlayer';
import { COMPONENT_REGISTRY_PROVIDER } from '../../../../../questions/player/component-registry';

@Component({
  selector: 'app-question-detail',
  standalone: true,
  imports: [
    CommonModule,
    DynamicQuestionRendererDirective
  ],
   providers: [COMPONENT_REGISTRY_PROVIDER],
  templateUrl: './question-detail.component.html',
  styleUrl: './question-detail.component.scss'
})
export class QuestionDetailComponent implements OnInit {

  @ViewChild(DynamicQuestionRendererDirective)
  renderer!: DynamicQuestionRendererDirective;

  @Input({ required: true })
  questionId!: string;

  @Input({ required: true })
  courseOfferingId!: string;

  @Output()
  cancel = new EventEmitter<void>();

  private qs = inject(QuestionCatalogService);

  slug = '';
  instanceId = '';
  renderedHtml = '';

  loading = true;
  submitting = false;
  shuffling = false;

  error = '';

  result: SubmissionResult | null = null;

  showCorrectAnswer = false;
  correctAnswers: Record<string, unknown> | null = null;
  loadingAnswers = false;

  bestScore: number | null = null;
  newBest = false;

  ngOnInit(): void {
    this.loadInstance();
  }

  private loadInstance(): void {

    console.log('courseOfferingId:', this.courseOfferingId);
    console.log('questionId:', this.questionId);

    this.loading = true;
    this.error = '';

    this.qs.createInstance(
      this.questionId,
      this.courseOfferingId
    ).subscribe({

      next: instance => {

        this.instanceId = instance.instanceId;
        this.renderedHtml = instance.renderedHtml;
        this.showCorrectAnswer = instance.showCorrectAnswer;
        this.bestScore = instance.bestScore ?? null;

        this.loading = false;
      },

      error: () => {

        this.error = 'Failed to load question. Make sure the backend and Python service are running.';
        this.loading = false;

      }

    });
  }

  submit(): void {

    if (!this.renderer) return;

    const answers = this.renderer.getAnswers();

    this.submitting = true;
    this.result = null;
    this.error = '';

    this.qs.submitAnswer(this.questionId, this.instanceId,  this.courseOfferingId, answers).subscribe({

      next: result => {

        this.result = result;
        this.submitting = false;

        this.renderer.setFeedback(result.feedback);

        const serverBest = result.bestScore ?? result.score;

        this.newBest =
          this.bestScore === null ||
          result.score > this.bestScore;

        this.bestScore = serverBest;

      },

      error: () => {

        this.error = 'Submission failed. Please try again.';
        this.submitting = false;

      }

    });
  }

  shuffle(): void {

    this.shuffling = true;
    this.result = null;
    this.newBest = false;
    this.error = '';
    this.correctAnswers = null;

    this.qs.createInstance(
      this.questionId,
      this.courseOfferingId
    ).subscribe({

      next: instance => {

        this.renderedHtml = '';

        setTimeout(() => {

          this.instanceId = instance.instanceId;
          this.renderedHtml = instance.renderedHtml;
          this.showCorrectAnswer = instance.showCorrectAnswer;
          this.bestScore = instance.bestScore ?? this.bestScore;

          this.shuffling = false;

        });

      },

      error: () => {

        this.error = 'Failed to generate a new variant. Please try again.';
        this.shuffling = false;

      }

    });
  }

  revealAnswers(): void {

    this.loadingAnswers = true;
    this.error = '';

    this.qs.getCorrectAnswers(this.instanceId).subscribe({

      next: answers => {

        this.correctAnswers = answers;
        this.loadingAnswers = false;

      },

      error: () => {

        this.error = 'Could not load correct answers.';
        this.loadingAnswers = false;

      }

    });
  }

  goBack(): void {
    this.cancel.emit();
  }

  get scorePercent(): number {
    return Math.round((this.result?.score ?? 0) * 100);
  }

  get bestScorePercent(): number {
    return Math.round((this.bestScore ?? 0) * 100);
  }

  get hasBestScore(): boolean {
    return this.bestScore !== null;
  }

  get passed(): boolean {
    return (this.result?.score ?? 0) >= 1;
  }

  objectKeys(obj: Record<string, unknown>): string[] {
    return Object.keys(obj);
  }

  get solutionCode(): string | null {

    const s = this.correctAnswers?.['solution'];

    return typeof s === 'string' ? s : null;
  }

  get fieldKeys(): string[] {

    if (!this.correctAnswers) return [];

    return Object.keys(this.correctAnswers)
      .filter(k => k !== 'solution')
      .filter(k => this.isDisplayable(this.correctAnswers![k]));

  }

  private isDisplayable(v: unknown): boolean {

    if (v === null) return true;

    const t = typeof v;

    if (t === 'string' || t === 'number' || t === 'boolean') {
      return true;
    }

    if (Array.isArray(v)) {
      return v.every(e => this.isDisplayable(e));
    }

    return false;
  }

  get hasReveal(): boolean {
    return !!this.solutionCode || this.fieldKeys.length > 0;
  }

  formatAnswer(value: unknown): string {

    if (Array.isArray(value)) {
      return value.join(', ');
    }

    return String(value);
  }

}
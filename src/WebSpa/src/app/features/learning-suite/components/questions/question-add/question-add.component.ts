import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';

import { QuestionCatalogService } from '../services/question-catalog.service';
import { DynamicQuestionRendererDirective } from '../player/dynamic-question-renderer.directive';
import { COMPONENT_REGISTRY_PROVIDER } from '../player/component-registry';

const DEFAULT_TEMPLATE = `<pl-question-panel>
  <p>Your question text here. Use {{params.x}} for random values.</p>
</pl-question-panel>
<pl-number-input answers-name="result" label="Answer" atol="0"></pl-number-input>`;

@Component({
  selector: 'app-question-add',
  standalone: true,
  imports: [CommonModule, FormsModule, DynamicQuestionRendererDirective],
  providers: [COMPONENT_REGISTRY_PROVIDER],
  templateUrl: './question-add.component.html',
  styleUrls: ['./question-add.component.scss'],
})
export class QuestionAddComponent implements OnInit {
  activeTab: 'form' | 'preview' = 'form';

  title = '';
  topic = '';
  tags = '';
  template = DEFAULT_TEMPLATE;
  generatorKey = '';
  generators: { key: string; description: string }[] = [];
  saving = false;
  error = '';

  constructor(private qs: QuestionCatalogService, private router: Router) {}

  ngOnInit(): void {
    this.qs.getGenerators().subscribe({
      next: gens => (this.generators = gens),
      error: () => (this.generators = []),
    });
  }

  get selectedDescription(): string {
    return this.generators.find(g => g.key === this.generatorKey)?.description ?? '';
  }

  save(): void {
    if (!this.title.trim()) { this.error = 'Title is required.'; return; }
    if (!this.template.trim()) { this.error = 'Template is required.'; return; }
    if (!this.generatorKey.trim()) { this.error = 'A generation logic key is required.'; return; }

    this.saving = true;
    this.error = '';

    this.qs.createQuestion({
      title: this.title.trim(),
      topic: this.topic.trim(),
      tags: this.tags,
      template: this.template,
      generatorKey: this.generatorKey.trim(),
    }).subscribe({
      next: () => this.router.navigate(['/learning-suite/questions']),
      error: err => {
        this.error = err?.status === 403
          ? 'You do not have permission to add questions.'
          : 'Failed to save question. Make sure the backend is running.';
        this.saving = false;
      },
    });
  }

  goBack(): void {
    this.router.navigate(['/learning-suite/questions']);
  }
}

export interface IQuestionCatalogParent{
details: IQuestionCatalogItem,
detailList:IQuestionCatalogItem[];
courseOfferingName: string;
}

export interface IQuestionCatalogItem {
  questionId:string;
  courseOfferingId: string;
  slug: string;
  title: string;
  topic: string;
  tags: string[];
  week?: number | null;
  day?: number | null;
}
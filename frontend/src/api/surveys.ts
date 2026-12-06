import { apiRequest } from './client'

export type SurveyStatus = 'Draft' | 'Template' | 'Active'
export type QuestionType = 'SingleChoice' | 'MultipleChoice' | 'Text' | 'Rating'

export interface QuestionRequest {
  text: string
  type: QuestionType
  isRequired: boolean
  options: string[]
  scaleMax: number | null
}

export interface CreateSurveyRequest {
  title: string
  description: string | null
  status: SurveyStatus
  questions: QuestionRequest[]
}

export interface QuestionResponse extends QuestionRequest {
  id: string
  order: number
}

export interface SurveyResponse {
  id: string
  title: string
  description: string | null
  status: SurveyStatus
  organizerId: string
  createdAt: string
  questions: QuestionResponse[]
}

export const createSurveysPermission = 'surveys.create'

export const surveysApi = {
  create: (accessToken: string, body: CreateSurveyRequest) =>
    apiRequest<SurveyResponse>('/api/surveys', { method: 'POST', body, accessToken }),
}

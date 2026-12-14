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
  updatedAt?: string | null
  questions: QuestionResponse[]
}

export type UpdateSurveyRequest = CreateSurveyRequest

export interface SurveySummary {
  id: string
  title: string
  status: SurveyStatus
  questionCount: number
  createdAt: string
  updatedAt: string | null
}

export interface MySurveysResponse {
  surveys: SurveySummary[]
}

export const editableStatuses: readonly SurveyStatus[] = ['Draft', 'Template']

export const statusLabels: Record<SurveyStatus, string> = {
  Draft: 'Nacrt',
  Template: 'Predložak',
  Active: 'Objavljena',
}

export const createSurveysPermission = 'surveys.create'

export const surveysApi = {
  create: (accessToken: string, body: CreateSurveyRequest) =>
    apiRequest<SurveyResponse>('/api/surveys', { method: 'POST', body, accessToken }),
  mine: (accessToken: string) => apiRequest<MySurveysResponse>('/api/surveys/mine', { accessToken }),
  get: (accessToken: string, id: string) => apiRequest<SurveyResponse>(`/api/surveys/${id}`, { accessToken }),
  update: (accessToken: string, id: string, body: UpdateSurveyRequest) =>
    apiRequest<SurveyResponse>(`/api/surveys/${id}`, { method: 'PUT', body, accessToken }),
  duplicate: (accessToken: string, id: string) =>
    apiRequest<SurveyResponse>(`/api/surveys/${id}/duplicate`, { method: 'POST', accessToken }),
}

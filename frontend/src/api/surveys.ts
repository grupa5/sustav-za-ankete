import { apiRequest } from './client'

// Mirrors StudentSurveys.Core/Enums (serialized as strings by the API).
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

/** Policy name from StudentSurveys.Api/Authorization/Policies.cs (CreateSurveys). */
export const createSurveysPermission = 'surveys.create'

export const surveysApi = {
  create: (accessToken: string, body: CreateSurveyRequest) =>
    apiRequest<SurveyResponse>('/api/surveys', { method: 'POST', body, accessToken }),
}

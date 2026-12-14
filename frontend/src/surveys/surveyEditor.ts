import { ApiError } from '../api/client'
import {
  editableStatuses,
  surveysApi,
  type SurveyResponse,
  type SurveyStatus,
  type SurveySummary,
} from '../api/surveys'
import {
  fromServerErrors,
  fromSurvey,
  hasErrors,
  toCreateRequest,
  validateSurvey,
  type SurveyDraft,
  type SurveyFormErrors,
} from './surveyDraft'

type AuthorizedRequest = <T>(call: (accessToken: string) => Promise<T>) => Promise<T>

export const checkFieldsMessage = 'Provjerite označena polja.'

export type SaveResult =
  | { ok: true; survey: SurveyResponse }
  | { ok: false; errors: SurveyFormErrors; message: string }

export interface EditableSurvey {
  draft: SurveyDraft
  status: SurveyStatus
  editable: boolean
}

export interface SurveyEditor {
  listMine(): Promise<SurveySummary[]>
  loadForEdit(id: string): Promise<EditableSurvey>
  save(draft: SurveyDraft, status: SurveyStatus, surveyId?: string): Promise<SaveResult>
  duplicate(id: string): Promise<SurveyResponse>
}

export function createSurveyEditor(authorizedRequest: AuthorizedRequest): SurveyEditor {
  return {
    async listMine() {
      const response = await authorizedRequest(surveysApi.mine)
      return response.surveys
    },

    async loadForEdit(id) {
      const survey = await authorizedRequest((token) => surveysApi.get(token, id))
      return { draft: fromSurvey(survey), status: survey.status, editable: editableStatuses.includes(survey.status) }
    },

    async save(draft, status, surveyId) {
      const clientErrors = validateSurvey(draft, status)
      if (hasErrors(clientErrors)) return { ok: false, errors: clientErrors, message: checkFieldsMessage }

      const body = toCreateRequest(draft, status)
      try {
        const survey = await authorizedRequest((token) =>
          surveyId ? surveysApi.update(token, surveyId, body) : surveysApi.create(token, body),
        )
        return { ok: true, survey }
      } catch (error) {
        if (!(error instanceof ApiError)) throw error

        if (error.code === 'Survey.NoQuestions')
          return { ok: false, errors: { byQuestion: {}, questions: error.message }, message: checkFieldsMessage }
        if (Object.keys(error.fieldErrors).length > 0)
          return { ok: false, errors: fromServerErrors(error.fieldErrors, draft.questions), message: checkFieldsMessage }
        return { ok: false, errors: { byQuestion: {} }, message: error.message }
      }
    },

    duplicate(id) {
      return authorizedRequest((token) => surveysApi.duplicate(token, id))
    },
  }
}

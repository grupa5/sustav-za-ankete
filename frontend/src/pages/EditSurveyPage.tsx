import { useParams } from 'react-router-dom'
import { SurveyFormPage } from './SurveyFormPage'

export function EditSurveyPage() {
  const { id } = useParams<{ id: string }>()
  return <SurveyFormPage key={id} surveyId={id} />
}

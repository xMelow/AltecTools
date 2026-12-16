import { LabelPreview, LabelPreviewRequest } from "../types/label";
import { throwApiError } from "./apiError"

export async function getTSPLLabelPreview(data: LabelPreviewRequest): Promise<LabelPreview> {
    const res = await fetch('/api/tspl/preview', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(data)
    })

    if (!res.ok) await throwApiError(res, "Failed to get TSPL label preview")

    const response = await res.json()
    const labelPreview = {src: "data:image/png;base64," + response.labelPreview, labelWidth: response.previewWidth, labelHeight: response.previewHeight }

    return labelPreview
}

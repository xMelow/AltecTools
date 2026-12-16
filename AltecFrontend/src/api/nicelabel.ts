import { NiceLabelLabel, NiceLabelPreview } from "../types/nicelabel"
import { Printer } from "../types/printer"
import { throwApiError } from "./apiError"

export async function getPrintersList(): Promise<Printer[]> {
    const res = await fetch(`/api/nicelabel/printers`)

    if (!res.ok) await throwApiError(res, "Failed to fetch printers")

    const data = await res.json()
    return data
}

export async function getNiceLabelLabelDetails(file: File): Promise<NiceLabelLabel> {
    const formData = new FormData()
    formData.append("label", file)
    
    const res = await fetch(`/api/NiceLabel/labelDetails`, {
        method: 'POST',
        body: formData
    })

    if (!res.ok) await throwApiError(res, "Failed to get label details")

    const data = await res.json()
    return data
}

export async function getLabelPreview(data: NiceLabelPreview): Promise<string> {
    const formData = new FormData()
    formData.append("label", data.file)
    formData.append("width", data.width.toString())
    formData.append("height", data.height.toString())
    
    const res = await fetch(`/api/NiceLabel/labelPreview`, {
        method: 'POST',
        body: formData
    })

    if (!res.ok) await throwApiError(res, "Failed to get label preview")

    const result = await res.json()
    return result
}


export async function throwApiError(res: Response, fallback: string): Promise<never> {
    const body = await res.json().catch(() => null);
    
    const validationMessages = body?.errors
        ? Object.values(body.errors).flat().join(" ")
        : undefined

    throw new Error(body?.detail ?? validationMessages ?? fallback)
}

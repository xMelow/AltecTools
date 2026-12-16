

export async function throwApiError(res: Response, fallback: string): Promise<never> {
    const body = await res.json().catch(() => null);

    throw new Error(body?.detail ?? fallback)
}

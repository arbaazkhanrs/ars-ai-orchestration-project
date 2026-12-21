import { GoogleGenAI } from "@google/genai";

export async function generateAgentJSON(prompt: string): Promise<any> {
  const apiKey = process.env.GEMINI_API_KEY?.trim();
  if (!apiKey) {
    throw new Error("Set GEMINI_API_KEY in the server environment before running orchestration.");
  }

  const client = new GoogleGenAI({ apiKey });
  try {
    const response = await client.models.generateContent({
      model: "gemini-3.5-flash",
      contents: [{ role: "user", parts: [{ text: prompt }] }],
      config: { responseMimeType: "application/json" },
    });
    const text = response.text;
    if (!text) {
      throw new Error("The model returned an empty response.");
    }
    return JSON.parse(text);
  } catch {
    // Provider exceptions can contain request details and should not reach the browser.
    throw new Error("Gemini could not generate a valid response. Check the server configuration and try again.");
  }
}

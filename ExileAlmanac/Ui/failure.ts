/** Why a command did not succeed, or an empty text when it did. */
export const failure = (result: { isSuccess: boolean; validationResults: { message: string }[] }) =>
    result.isSuccess ? '' : result.validationResults[0]?.message ?? 'That could not be saved. Try again.';

// A picture arrives once as a data address and is kept as a blob: the page then refers to it by a short address, so a table of many rows does not carry the picture in every row.
export async function Create(dataUri) {
    const response = await fetch(dataUri);
    const blob = await response.blob();

    return URL.createObjectURL(blob);
}

export function Revoke(blobUri) {
    URL.revokeObjectURL(blobUri);
}

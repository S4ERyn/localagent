namespace LocalAgent.Models;

public record Memory(
    string Content,
    float[] Embedding,
    DateTime CreatedAt
);
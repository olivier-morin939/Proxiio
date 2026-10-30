using Entities;

namespace RepositoryContracts
{

    public interface IPostLikesRepository
    {

        /// <summary>
        /// Ajoute un like à une entité de type PostLike de manière asynchrone.
        /// </summary>
        /// <param name="newPostLike">L'entité PostLike à ajouter.</param>
        /// <returns>Une tâche représentant l'opération asynchrone, contenant l'entité PostLike ajoutée.</returns>
        Task<PostLike> AddLikeToEntity(PostLike newPostLike);

        /// <summary>
        /// Supprime un like associé à une entité spécifiée.
        /// </summary>
        /// <param name="postLikeToDelete">Le like à supprimer.</param>
        /// <returns>true si le like a été supprimé avec succès ; sinon, false.</returns>
        Task<bool> RemoveLikeToEntity(PostLike postLikeToDelete);

    }
}

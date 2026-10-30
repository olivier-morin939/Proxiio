using ServiceContracts.DTO;
using ServiceContracts.DTO.PostLikes;

namespace ServiceContracts
{

    /// <summary>
    /// This is the contracts of the PostLikeService allowing to add/remove likes to post and users
    /// </summary>
    public interface IPostLikesService
    {
        
        /// <summary>
        /// Ajoute un like à une entité de publication.
        /// </summary>
        /// <param name="postLikeRequest">Requête contenant les informations nécessaires pour ajouter un like.</param>
        /// <returns>Une tâche asynchrone qui retourne la réponse après l'ajout du like.</returns>
        Task<PostLikeResponse> AddLikeToEntity(AddPostLikeRequest postLikeRequest);

        /// <summary>
        /// Supprime un like associé à une entité spécifiée.
        /// </summary>
        /// <param name="deletePostLikeRequest">Objet contenant les informations nécessaires pour identifier le like à supprimer.</param>
        /// <returns>true si la suppression a réussi ; sinon, false.</returns>
        Task<bool> DeleteLikeToEntity(DeletePostLikeRequest deletePostLikeRequest);
    }
}

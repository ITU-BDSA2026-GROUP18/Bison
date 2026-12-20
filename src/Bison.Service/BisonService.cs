namespace Bison.Service;

using System.Globalization;
using Bison.Domain;
using Bison.Domain.DBObjects;
using Microsoft.VisualBasic;

public record ObservationViewModel(
	string Author,
	string Message,
	string Timestamp,
	int Id = 0,
	string? ImageUrl = null,
	int Likes = 0,
	bool LikedByCurrentUser = false
);

public record CommentViewModel(
	int Id,
	string Author,
	string Message,
	string Timestamp,
	int ObservationId = 0,
	int? ParentCommentId = null,
	List<CommentViewModel>? Replies = null
);

public record ProposalViewModel(
	string Author,
	string Message,
	string DwcTaxonId,
	string VernacularName,
	string Timestamp,
	int ObservationId = 0
);

public interface IObservationService
{
	public List<ObservationViewModel> GetObservations(
		int page,
		int pageSize = 32,
		string? currentUserId = null
	);
	public List<ObservationViewModel> GetObservationsFromAuthor(
		string author,
		int page,
		int pageSize = 32,
		string? currentUserId = null
	);
	public List<CommentViewModel> GetCommentsFromAuthor(string author, int page, int pageSize = 32);
	public List<ProposalViewModel> GetProposalsFromAuthor(
		string author,
		int page,
		int pageSize = 32
	);
	public ObservationViewModel? GetObservationById(
		int observationId,
		string? currentUserId = null
	);
	public List<CommentViewModel> GetCommentsForObservation(
		int observationId,
		bool onlyRootComments
	);
	public List<ProposalViewModel> GetProposalsForObservation(int observationId);
	public List<ObservationViewModel> GetObservationsByTaxon(
		int taxonId,
		int page,
		int pageSize = 32,
		string? currentUserId = null
	);

	// Like GetObservationsByTaxon, but only observations from users that currentUserId follows.
	public List<ObservationViewModel> GetFollowingObservationsByTaxon(
		string currentUserId,
		int taxonId,
		int page,
		int pageSize = 32
	);

	public LikeResult ToggleLike(int observationId, string userId);
	public Task RemoveLikesFromUserId(string userId);

	public int AddCommentToObservation(
		int observationId,
		string authorId,
		string content,
		int? parentCommentId = null
	);

	public int AddProposalToObservation(
		int observationId,
		string authorId,
		string content,
		int taxonId
	);
	Task<int> AddObservationAsync(string authorId, string text, int taxonId, Stream? image);

	public Task<int> ReassignPostsFromUserId(string userId);
}

public class ObservationService : IObservationService
{
	// These would normally be loaded from a database for example
	private readonly IPostRepository _repository;

	public ObservationService(IPostRepository repository)
	{
		_repository = repository;
	}

	public List<ObservationViewModel> GetObservations(
		int page,
		int pageSize = 32,
		string? currentUserId = null
	)
	{
		return ToViewModels(_repository.GetObservations(page, pageSize), currentUserId);
	}

	public List<ObservationViewModel> GetObservationsFromAuthor(
		string author,
		int page,
		int pageSize = 32,
		string? currentUserId = null
	)
	{
		return ToViewModels(
			_repository.GetObservationsByAuthor(author, page, pageSize),
			currentUserId
		);
	}

	public ObservationViewModel? GetObservationById(int observationId, string? currentUserId = null)
	{
		var observation = _repository.GetObservationById(observationId);
		if (observation is not null)
			return ToViewModels([observation], currentUserId)[0];
		return null;
	}

	public List<CommentViewModel> GetCommentsForObservation(
		int observationId,
		bool onlyRootComments
	)
	{
		var result = new List<CommentViewModel>();

		foreach (var comment in _repository.GetCommentsForObservation(observationId))
		{
			if (onlyRootComments && comment.ParentCommentId.HasValue)
			{
				continue;
			}
			result.Add(ToViewModel(comment));
		}

		return result;
	}

	public List<CommentViewModel> GetCommentsFromAuthor(string author, int page, int pageSize = 32)
	{
		var result = new List<CommentViewModel>();

		foreach (var comment in _repository.GetCommentsByAuthor(author, page, pageSize))
		{
			result.Add(ToViewModel(comment));
		}

		return result;
	}

	public List<ProposalViewModel> GetProposalsForObservation(int observationId)
	{
		var result = new List<ProposalViewModel>();

		foreach (var proposal in _repository.GetProposalsForObservation(observationId))
		{
			result.Add(ToViewModel(proposal));
		}

		return result;
	}

	public List<ProposalViewModel> GetProposalsFromAuthor(
		string author,
		int page,
		int pageSize = 32
	)
	{
		var result = new List<ProposalViewModel>();

		foreach (var proposal in _repository.GetProposalsByAuthor(author, page, pageSize))
		{
			result.Add(ToViewModel(proposal));
		}

		return result;
	}

	public List<ObservationViewModel> GetObservationsByTaxon(
		int taxonId,
		int page,
		int pageSize = 32,
		string? currentUserId = null
	)
	{
		Taxon taxon;
		if (taxonId < 0 || (taxon = _repository.GetTaxonById(taxonId)) == null)
		{
			return GetObservations(page, pageSize, currentUserId);
		}

		var observations = ObservationFilter
			.FilterBy(taxon, _repository.GetObservations())
			.Skip((page - 1) * pageSize)
			.Take(pageSize);
		return ToViewModels(observations, currentUserId);
	}

	public List<ObservationViewModel> GetFollowingObservationsByTaxon(
		string currentUserId,
		int taxonId,
		int page,
		int pageSize = 32
	)
	{
		Taxon taxon;
		if (taxonId < 0 || (taxon = _repository.GetTaxonById(taxonId)) == null)
		{
			return ToViewModels(
				_repository.GetObservationsByFollowedAuthors(currentUserId, page, pageSize),
				currentUserId
			);
		}

		var observations = ObservationFilter
			.FilterBy(taxon, _repository.GetObservationsByFollowedAuthors(currentUserId))
			.Skip((page - 1) * pageSize)
			.Take(pageSize);
		return ToViewModels(observations, currentUserId);
	}

	public LikeResult ToggleLike(int observationId, string userId)
	{
		return _repository.ToggleLike(observationId, userId);
	}

	public Task RemoveLikesFromUserId(string userId)
	{
		return _repository.RemoveLikesByUserId(userId);
	}

	public int AddCommentToObservation(
		int observationId,
		string authorId,
		string content,
		int? parentCommentId = null
	)
	{
		Comment comment = _repository.AddCommentToObservation(
			observationId,
			authorId,
			content,
			parentCommentId
		);
		return comment.PostId;
	}

	public int AddProposalToObservation(
		int observationId,
		string authorId,
		string content,
		int taxonId
	)
	{
		Proposal proposal = _repository.AddProposalToObservation(
			observationId,
			authorId,
			content,
			taxonId
		);
		return proposal.PostId;
	}

	public Task<int> ReassignPostsFromUserId(string userId)
	{
		return _repository.ReassignPostsByUserId(userId);
	}

	private List<ObservationViewModel> ToViewModels(
		IEnumerable<Observation> observations,
		string? currentUserId
	)
	{
		var list = observations.ToList();
		var likedIds = string.IsNullOrEmpty(currentUserId)
			? []
			: _repository.GetLikedObservationIds(currentUserId, list.Select(o => o.PostId));
		return list.Select(o => ToViewModel(o, likedIds.Contains(o.PostId))).ToList();
	}

	private static ObservationViewModel ToViewModel(Observation o, bool likedByCurrentUser)
	{
		return new ObservationViewModel(
			o.Author.Name,
			o.Text,
			o.AuthorId == Bison.Domain.Constants.DeletedUserID
				? ""
				: o.PubDate.ToString("MM/dd/yy H:mm:ss", CultureInfo.InvariantCulture),
			o.PostId,
			o.ImageUrl,
			o.Likes,
			likedByCurrentUser
		);
	}

	private static CommentViewModel ToViewModel(Comment c)
	{
		return new CommentViewModel(
			c.PostId,
			c.Author.Name,
			c.Text,
			c.AuthorId == Bison.Domain.Constants.DeletedUserID
				? ""
				: c.PubDate.ToString("MM/dd/yy H:mm:ss", CultureInfo.InvariantCulture),
			c.ObservationId,
			c.ParentCommentId,
			c.Replies.OrderBy(r => r.PubDate).Select(ToViewModel).ToList()
		);
	}

	private static ProposalViewModel ToViewModel(Proposal p)
	{
		return new ProposalViewModel(
			p.Author.Name,
			p.Text,
			p.Taxon.DwcTaxonId,
			p.Taxon.VernacularName,
			p.AuthorId == Bison.Domain.Constants.DeletedUserID
				? ""
				: p.PubDate.ToString("MM/dd/yy H:mm:ss", CultureInfo.InvariantCulture),
			p.ObservationId
		);
	}

	public async Task<int> AddObservationAsync(
		string authorId,
		string text,
		int taxonId,
		Stream? image
	)
	{
		byte[]? bytes = null;
		string? type = null;

		if (image is { Length: > 0 } file)
		{
			if (file.Length > Bison.Domain.Constants.MaxImageBytes)
				throw new ArgumentException("Image is too large (max 5 MB).");

			using var ms = new MemoryStream();
			await file.CopyToAsync(ms);
			bytes = ms.ToArray();
			type =
				ImageSniffer.Detect(bytes)
				?? throw new ArgumentException("Unsupported image type.");
		}

		var obs = _repository.AddObservation(authorId, text, taxonId, bytes, type);
		return obs.PostId;
	}
}

public class UnixTime
{
	public static string UnixTimeStampToDateTimeString(double unixTimeStamp)
	{
		// Unix timestamp is seconds past epoch
		DateTime dateTime = new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc);
		dateTime = dateTime.AddSeconds(unixTimeStamp);
		return dateTime.ToString("MM/dd/yy H:mm:ss");
	}
}

CREATE PROCEDURE dbo.spMatchupEntries_GetByMatchup
	@MatchupId int
AS
BEGIN
	-- SET NOCOUNT ON added to prevent extra result sets from
	-- interfering with SELECT statements.
	SET NOCOUNT ON;

	select e.*
	from dbo.MatchupEntries e
	where e.MatchupId = @MatchupId;
END
GO

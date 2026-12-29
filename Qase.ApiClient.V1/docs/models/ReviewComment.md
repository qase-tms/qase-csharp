# Qase.ApiClient.V1.Model.ReviewComment

## Properties

Name | Type | Description | Notes
------------ | ------------- | ------------- | -------------
**Hash** | **Guid** | Comment hash, unique identifier of the comment. | [optional] 
**Content** | **string** | Comment text in Markdown. | [optional] 
**AuthorUuid** | **Guid** | Author UUID of the comment creator (see &#x60;GET /author&#x60;). | [optional] 
**Attachments** | [**List&lt;AttachmentHash&gt;**](AttachmentHash.md) |  | [optional] 
**CreatedAt** | **DateTime** |  | [optional] 
**UpdatedAt** | **DateTime** |  | [optional] 

[[Back to Model list]](../../README.md#documentation-for-models) [[Back to API list]](../../README.md#documentation-for-api-endpoints) [[Back to README]](../../README.md)

